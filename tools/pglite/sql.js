// SQL tasks of the site: PostgreSQL in the browser through PGlite.
// One database serves all runs. Each run happens in a transaction that is rolled back, so tasks never see
// each other's tables and every run starts from the task's setup.
// Built into src/Override.Web/wwwroot/lib/pglite/sql.js with `npm run build`; the site loads it on demand.

import { PGlite } from "@electric-sql/pglite";

class Rollback extends Error {
    constructor(result) {
        super("rollback");
        this.result = result;
    }
}

let database;

// Dates and times stay as PostgreSQL prints them ("2026-01-05"), not as JavaScript dates in UTC.
const asText = (value) => value;
const parsers = { 1082: asText, 1083: asText, 1114: asText, 1184: asText, 1266: asText };

// The file system image is passed in when it was copied as pglite-fs.bin; otherwise PGlite loads its
// files by itself from next to this module.
function open() {
    database ??= (async () => {
        const image = await fetch(new URL("./pglite-fs.bin", import.meta.url));
        return image.ok ? PGlite.create({ fsBundle: await image.blob(), parsers }) : PGlite.create({ parsers });
    })().catch((error) => {
        database = undefined;
        throw error;
    });

    return database;
}

/** Values as text, so the site compares them the same way whatever their type. */
function show(value) {
    if (value === null || value === undefined)
        return "NULL";

    if (value instanceof Date)
        return value.toISOString();

    if (typeof value === "object")
        return JSON.stringify(value);

    return String(value);
}

// What a run can leave behind if the query ends the surrounding transaction itself (COMMIT, or ROLLBACK
// followed by more statements): objects outside the system schemas, and settings changed in the session.
const leftovers = `
    SELECT n.nspname
    FROM pg_namespace n
    WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
      AND n.nspname NOT LIKE 'pg\\_%'
      AND (n.nspname <> 'public'
           OR EXISTS (SELECT 1 FROM pg_class c WHERE c.relnamespace = n.oid)
           OR EXISTS (SELECT 1 FROM pg_type t WHERE t.typnamespace = n.oid)
           OR EXISTS (SELECT 1 FROM pg_proc p WHERE p.pronamespace = n.oid))`;

const changedSettings = "SELECT 1 FROM pg_settings WHERE source = 'session'";

/** Brings the database back to empty, so the next run's setup does not meet the tables of this one. */
async function clean(db) {
    // Closes a transaction the query may have opened and left; outside a transaction it is only a warning.
    await db.exec("ROLLBACK");

    const schemas = await db.query(leftovers, [], { rowMode: "array" });
    const settings = await db.query(changedSettings);
    if (schemas.rows.length === 0 && settings.rows.length === 0)
        return;

    for (const [name] of schemas.rows)
        await db.exec(`DROP SCHEMA "${name.replaceAll('"', '""')}" CASCADE`);

    await db.exec("CREATE SCHEMA IF NOT EXISTS public");
    // Drops temporary tables and resets settings; it cannot run inside a transaction, so on its own.
    await db.exec("DISCARD ALL");
}

/**
 * Runs the setup and then the query, and returns the result of the last statement of the query:
 * { ok: true, columns, rows } with rows as arrays of text, or { ok: false, error }.
 */
export async function run(setup, query) {
    const db = await open();

    try {
        return await attempt(db, setup, query);
    } finally {
        await clean(db).catch(() => {});
    }
}

async function attempt(db, setup, query) {
    try {
        await db.transaction(async (tx) => {
            if (setup)
                await tx.exec(setup);

            // Rows as arrays: two columns with the same name (e.name, m.name) would collide in an object.
            const results = await tx.exec(query, { rowMode: "array" });
            const last = results.length > 0 ? results[results.length - 1] : { fields: [], rows: [] };
            const columns = last.fields.map((field) => field.name);
            const rows = last.rows.map((row) => row.map(show));
            throw new Rollback({ ok: true, error: null, columns, rows });
        });
    } catch (error) {
        if (error instanceof Rollback)
            return error.result;

        return { ok: false, error: error?.message ?? String(error), columns: [], rows: [] };
    }

    return { ok: false, error: "The query was not run.", columns: [], rows: [] };
}
