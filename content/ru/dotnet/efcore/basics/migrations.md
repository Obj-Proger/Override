---
id: efcore.basics.migrations
title: Миграции
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 2
requires: [efcore.basics.dbcontext]
quickCheck: [migration-files, history-table, rename-loss, migrate-at-startup]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-schema-drift
type: choice
prompt: Разработчик добавил свойство Note в класс Order. На его машине всё работает, а в production приложение падает с ошибкой «column note does not exist». Чего не хватило?
options:
  - "Изменения схемы базы: в production таблица осталась старой, нужен воспроизводимый способ применять изменения схемы"
  - "Перезапуска приложения"
  - "Пересборки в режиме Release"
  - "Индекса на столбец note"
answer: 0
explain: |
  Код и схема базы должны меняться вместе. Миграции — это изменения схемы, записанные в коде, которые одинаково применяются на любой базе.
```

::::

::::part Как работают миграции

### Проблема

Модель живёт в C#, а таблицы — в базе. Поменяли класс — нужно поменять и таблицу, причём одинаково на машине каждого разработчика, на тестовом стенде и в production. Писать `ALTER TABLE` вручную и помнить, где что уже применено, — путь к расхождениям.

### Миграция — изменение схемы в коде

```bash
dotnet ef migrations add AddOrderNote
```

Команда (из пакета `dotnet-ef` и `Microsoft.EntityFrameworkCore.Design`) сравнивает текущую модель с **последним снимком модели** и генерирует класс миграции:

```csharp
public partial class AddOrderNote : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "note", table: "orders", type: "text", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "note", table: "orders");
    }
}
```

- `Up` — применить изменение, `Down` — откатить.
- Имя файла начинается с отметки времени: `20261210093000_AddOrderNote`. По ней миграции упорядочиваются.
- Обновляется файл `ShopContextModelSnapshot.cs` — снимок модели после миграции. Следующая миграция будет сравниваться с ним, **а не с базой**.

Миграции и снимок коммитятся в репозиторий вместе с изменением модели.

### Применение

```bash
dotnet ef database update            # применить все неприменённые
dotnet ef database update AddStatus  # привести базу к состоянию после AddStatus (откатив более поздние)
dotnet ef database update 0          # откатить всё
dotnet ef migrations remove          # удалить последнюю, ещё не применённую миграцию
```

### Таблица истории

Какие миграции применены, EF Core хранит в самой базе — в таблице `__EFMigrationsHistory` (идентификатор миграции и версия EF Core). `database update` сравнивает список миграций в сборке с этой таблицей и выполняет недостающие по порядку, каждую в своей транзакции.

```quiz
id: migration-files
type: choice
prompt: С чем сравнивает модель команда dotnet ef migrations add, чтобы понять, что изменилось?
options:
  - "Со снимком модели (ModelSnapshot) из последней миграции в проекте"
  - "С текущей схемой базы данных"
  - "С таблицей __EFMigrationsHistory"
  - "С предыдущим коммитом в git"
answer: 0
explain: |
  Для создания миграции база не нужна: изменения вычисляются по снимку модели. Поэтому снимок обязательно коммитят вместе с миграциями.
variants:
  - prompt: Зачем в миграции метод Down?
    options:
      - "Чтобы откатить изменение: database update к более ранней миграции выполняет Down всех более поздних"
      - "Чтобы скачать данные из базы"
      - "Он вызывается после Up для проверки"
      - "Он нужен только для SQLite"
    explain: |
      `Up` применяет изменение схемы, `Down` — обратное действие. Откат идёт от последней миграции к целевой.
```

```quiz
id: history-table
type: choice
prompt: Откуда dotnet ef database update знает, какие миграции уже применены к базе?
options:
  - "Из таблицы __EFMigrationsHistory в самой базе"
  - "Из файла снимка модели"
  - "Из appsettings.json"
  - "Сравнивает схему базы со всеми миграциями"
answer: 0
explain: |
  Каждая применённая миграция записывается в таблицу истории. Неприменённые — те, что есть в сборке, но нет в таблице.
```

::::

::::part Опасные изменения

### Читайте сгенерированное

Генератор не знает ваших намерений. Классический пример — **переименование**: вы переименовали свойство `Comment` в `Note`, а EF Core видит «столбец comment пропал, столбец note появился» и генерирует `DropColumn` + `AddColumn`. Данные столбца будут **потеряны**. Инструмент предупредит: *An operation was scaffolded that may result in the loss of data*. Исправляют вручную:

```csharp
migrationBuilder.RenameColumn(name: "comment", table: "orders", newName: "note");
```

Каждую миграцию просматривают перед коммитом — как обычный код.

### Изменения данных

Миграция может менять не только схему. Например, новый обязательный столбец заполняется из старых данных:

```csharp
migrationBuilder.AddColumn<string>("status", "orders", nullable: true);
migrationBuilder.Sql("UPDATE orders SET status = CASE WHEN shipped THEN 'shipped' ELSE 'new' END");
migrationBuilder.AlterColumn<string>("status", "orders", nullable: false);
```

### NOT NULL на заполненной таблице

`AddColumn` с `nullable: false` и без значения по умолчанию на таблице со строками упадёт: существующим строкам нечего подставить. Нужно либо значение по умолчанию (`defaultValue: "new"`), либо три шага: добавить NULL-столбец, заполнить, сделать NOT NULL.

### Развёртывание без простоя

Пока новая версия выкатывается, старая ещё работает с той же базой. Изменения, ломающие старый код, — удаление и переименование столбцов, NOT NULL без значения по умолчанию, — разбивают на этапы (**expand / contract**):

1. **Расширить**: добавить новый столбец (допускающий NULL), не трогая старый.
2. Выкатить код, который пишет в оба столбца и читает новый; перенести старые данные.
3. **Сжать**: следующим релизом удалить старый столбец, когда его никто не использует.

```quiz
id: rename-loss
type: choice
prompt: Свойство Comment переименовали в Note и создали миграцию, не заглядывая в неё. Что произойдёт с данными при её применении?
options:
  - "Скорее всего, потеряются: генератор создаёт удаление старого столбца и добавление нового, а не переименование"
  - "Сохранятся: EF Core всегда распознаёт переименование"
  - "Миграция не создастся"
  - "Данные скопируются в новый столбец автоматически"
answer: 0
explain: |
  Генератор видит только «столбец пропал» и «столбец появился». Сгенерированные `DropColumn` и `AddColumn` заменяют вручную на `RenameColumn`.
variants:
  - prompt: При создании миграции появилось предупреждение «An operation was scaffolded that may result in the loss of data». Что делать?
    options:
      - "Открыть миграцию и проверить операции: удаление столбца или таблицы, сужение типа; при необходимости переписать вручную"
      - "Ничего, это стандартное сообщение"
      - "Удалить снимок модели"
      - "Применить миграцию дважды"
    explain: |
      Предупреждение означает, что в миграции есть операция, уничтожающая данные. Иногда это задумано, а иногда это переименование, ошибочно распознанное как удаление и добавление.
```

```quiz
id: not-null-column
type: choice
prompt: В таблицу с миллионом строк добавляется столбец status NOT NULL без значения по умолчанию. Что произойдёт при применении миграции?
options:
  - "Ошибка: существующим строкам нечего подставить в NOT NULL-столбец"
  - "Столбец заполнится пустыми строками"
  - "Столбец заполнится NULL, ограничение включится позже"
  - "EF Core сам подставит значение по умолчанию для типа"
answer: 0
explain: |
  Нужно задать `defaultValue` или сделать в три шага: NULL-столбец, заполнение через `Sql(...)`, затем NOT NULL.
```

::::

::::part Миграции в production

### Как применять

Варианты:

- **`Database.Migrate()` при старте приложения** — просто, но опасно: несколько экземпляров стартуют одновременно и применяют миграции наперегонки; приложению нужны права на изменение схемы; упавшая миграция роняет запуск.
- **SQL-скрипт**: `dotnet ef migrations script --idempotent` создаёт скрипт, который сам проверяет таблицу истории и применяет только недостающее. Его можно просмотреть и выполнить в CI/CD или передать администратору базы.
- **Bundle**: `dotnet ef migrations bundle` собирает исполняемый файл, который применяет миграции, — удобно запускать отдельным шагом развёртывания.

Для production обычно выбирают скрипт или bundle отдельным шагом перед выкаткой кода.

### EnsureCreated — не для миграций

`Database.EnsureCreated()` создаёт схему по текущей модели, **минуя** миграции и таблицу истории. Применить потом миграции к такой базе не получится. Он годится для тестов и прототипов.

### Командная работа

Два разработчика в разных ветках создали по миграции. После слияния у обеих один «родитель» в снимке, и снимок конфликтует в git. Решение: взять изменения из основной ветки, удалить свою миграцию (`migrations remove`, если не применена) и создать её заново поверх.

:::level middle

### Начальные данные

`HasData` в `OnModelCreating` задаёт справочные данные (статусы, страны), которые попадут в миграции как `InsertData`. Изменили данные — следующая миграция сгенерирует `UpdateData`. Для больших или зависящих от окружения данных лучше отдельный код заполнения.

### Блокировки при изменении схемы

`ALTER TABLE` в PostgreSQL берёт блокировку `ACCESS EXCLUSIVE`, пусть часто ненадолго. Опасны долгие операции: смена типа столбца с перезаписью таблицы, `CREATE INDEX` без `CONCURRENTLY` (блокирует запись). Индекс на большой таблице создают через `migrationBuilder.Sql("CREATE INDEX CONCURRENTLY ...")` в миграции без транзакции (`suppressTransaction: true`).

### Сжатие истории

Когда миграций сотни, их можно «схлопнуть»: удалить старые и создать одну начальную миграцию по текущей модели, пометив её применённой на существующих базах. Делают это осторожно и согласованно со всеми окружениями.

```quiz
id: create-index-concurrently
type: choice
prompt: Почему индекс на большой таблице в production создают через CREATE INDEX CONCURRENTLY, а не обычным CreateIndex из миграции?
options:
  - "Обычный CREATE INDEX блокирует запись в таблицу на всё время построения, CONCURRENTLY — нет"
  - "CONCURRENTLY строит индекс в несколько раз быстрее"
  - "Обычный CREATE INDEX не поддерживается в PostgreSQL"
  - "CONCURRENTLY создаёт уникальный индекс"
answer: 0
explain: |
  `CONCURRENTLY` дольше и не работает внутри транзакции, но не останавливает запись. Поэтому такую миграцию запускают с `suppressTransaction: true`.
```

:::

```quiz
id: migrate-at-startup
type: choice
prompt: Приложение запущено в трёх экземплярах и вызывает Database.Migrate() при старте. Какая проблема возможна при выкатке новой версии?
options:
  - "Экземпляры начнут применять одни и те же миграции одновременно"
  - "Migrate() работает только в Development"
  - "Миграции применятся трижды и создадут три копии таблиц"
  - "Никаких проблем, EF Core синхронизирует экземпляры сам"
answer: 0
explain: |
  Надёжнее применять миграции отдельным шагом развёртывания — идемпотентным скриптом или bundle — до запуска новой версии.
variants:
  - prompt: Чем идемпотентный скрипт (migrations script --idempotent) удобен для production?
    options:
      - "Его можно выполнить на базе в любом состоянии: он сам проверяет таблицу истории и применяет только недостающие миграции"
      - "Он откатывает все миграции"
      - "Он не требует подключения к базе"
      - "Он создаёт базу с нуля, удаляя данные"
    explain: |
      Каждая миграция в скрипте обёрнута проверкой «нет ли её уже в `__EFMigrationsHistory`». Скрипт можно просмотреть до выполнения.
```

```quiz
id: ensure-created
type: choice
prompt: Чем Database.EnsureCreated() отличается от Database.Migrate()?
options:
  - "EnsureCreated создаёт схему по текущей модели без миграций и таблицы истории; применять миграции к такой базе потом нельзя"
  - "Ничем, это синонимы"
  - "EnsureCreated применяет только последнюю миграцию"
  - "EnsureCreated удаляет базу перед созданием"
answer: 0
explain: |
  `EnsureCreated` удобен для тестов. Для баз, которые будут развиваться, — только миграции.
```

::::

::::practice

```quiz
id: plan-task
type: code
lang: csharp
prompt: |
  Допишите `MigrationPlanner.Plan` — как `database update` решает, что выполнить. `all` — миграции в сборке, `applied` — записи из таблицы истории. Миграции упорядочиваются по идентификатору (`string.CompareOrdinal`). Без цели (`target == null`) — `"Up <id>"` для каждой неприменённой по возрастанию. С целью: `"0"` — откатить всё; иначе цель должна быть в `all`, иначе `InvalidOperationException` с сообщением `"The migration '<target>' was not found."`. Сначала `"Down <id>"` для применённых миграций позже цели — от последней к первой, затем `"Up <id>"` для неприменённых до цели включительно — по возрастанию.
starter: |
  public static class MigrationPlanner
  {
      public static List<string> Plan(List<string> all, List<string> applied, string? target)
      {
      }
  }
tests: |
  var all = new List<string> { "20261203_AddStatus", "20261201_Initial", "20261210_AddNote", "20261205_AddIndex" };

  Assert.Equal(new List<string> { "Up 20261205_AddIndex", "Up 20261210_AddNote" },
      MigrationPlanner.Plan(all, new List<string> { "20261201_Initial", "20261203_AddStatus" }, null));

  Assert.Equal(new List<string>(), MigrationPlanner.Plan(all, new List<string>(all), null));

  Assert.Equal(new List<string> { "Down 20261210_AddNote", "Down 20261205_AddIndex" },
      MigrationPlanner.Plan(all, new List<string>(all), "20261203_AddStatus"));

  Assert.Equal(new List<string> { "Up 20261201_Initial", "Up 20261203_AddStatus" },
      MigrationPlanner.Plan(all, new List<string>(), "20261203_AddStatus"));

  Assert.Equal(new List<string> { "Down 20261203_AddStatus", "Down 20261201_Initial" },
      MigrationPlanner.Plan(all, new List<string> { "20261201_Initial", "20261203_AddStatus" }, "0"));

  var e = Assert.Throws<InvalidOperationException>(() => MigrationPlanner.Plan(all, new List<string>(), "AddStatus"));
  Assert.Equal("The migration 'AddStatus' was not found.", e.Message);
solution: |
  public static class MigrationPlanner
  {
      public static List<string> Plan(List<string> all, List<string> applied, string? target)
      {
          var sorted = all.OrderBy(m => m, StringComparer.Ordinal).ToList();
          var done = new HashSet<string>(applied);
          var result = new List<string>();

          int last;
          if (target is null) last = sorted.Count - 1;
          else if (target == "0") last = -1;
          else
          {
              last = sorted.IndexOf(target);
              if (last < 0)
                  throw new InvalidOperationException($"The migration '{target}' was not found.");
          }

          for (int i = sorted.Count - 1; i > last; i--)
          {
              if (done.Contains(sorted[i]))
                  result.Add("Down " + sorted[i]);
          }
          for (int i = 0; i <= last; i++)
          {
              if (!done.Contains(sorted[i]))
                  result.Add("Up " + sorted[i]);
          }
          return result;
      }
  }
explain: |
  Отметка времени в начале идентификатора делает порядок миграций однозначным, а таблица истории — источником правды о состоянии конкретной базы. Откат идёт строго в обратном порядке: каждая `Down` рассчитана на схему, которую оставила её же `Up`.
variants:
  - prompt: |
      Допишите `MigrationLinter.Check` — проверку операций миграции на опасность при развёртывании без простоя. Операции — строки вида `"<Операция> <таблица>.<столбец> ..."` или `"<Операция> <таблица>"`. Правила (сообщения — для каждой подходящей операции по порядку): `DropColumn x` → `"x: dropping a column breaks the running version"`; `RenameColumn x y` → `"x: renaming a column breaks the running version"`; `DropTable x` → `"x: dropping a table breaks the running version"`; `AddColumn x NOT NULL` без слова `DEFAULT` → `"x: NOT NULL column without default fails on existing rows"`; `CreateIndex x` без слова `CONCURRENTLY` → `"x: index creation blocks writes"`. Остальное — без замечаний. Слова в строке разделены пробелами.
    starter: |
      public static class MigrationLinter
      {
          public static List<string> Check(List<string> operations)
          {
          }
      }
    tests: |
      var warnings = MigrationLinter.Check(new List<string>
      {
          "AddColumn orders.note NULL",
          "AddColumn orders.status NOT NULL",
          "AddColumn orders.priority NOT NULL DEFAULT 0",
          "DropColumn orders.comment",
          "RenameColumn orders.total amount",
          "CreateIndex ix_orders_created",
          "CreateIndex ix_orders_status CONCURRENTLY",
          "DropTable legacy_orders",
          "CreateTable invoices",
      });
      Assert.Equal(new List<string>
      {
          "orders.status: NOT NULL column without default fails on existing rows",
          "orders.comment: dropping a column breaks the running version",
          "orders.total: renaming a column breaks the running version",
          "ix_orders_created: index creation blocks writes",
          "legacy_orders: dropping a table breaks the running version",
      }, warnings);
      Assert.Equal(0, MigrationLinter.Check(new List<string> { "CreateTable t", "AddColumn t.a NULL" }).Count);
    solution: |
      public static class MigrationLinter
      {
          public static List<string> Check(List<string> operations)
          {
              var result = new List<string>();
              foreach (var op in operations)
              {
                  var words = op.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                  string name = words[0], target = words[1];
                  bool Has(string w) => words.Contains(w);

                  string? warning = name switch
                  {
                      "DropColumn" => "dropping a column breaks the running version",
                      "RenameColumn" => "renaming a column breaks the running version",
                      "DropTable" => "dropping a table breaks the running version",
                      "AddColumn" when Has("NOT") && !Has("DEFAULT") => "NOT NULL column without default fails on existing rows",
                      "CreateIndex" when !Has("CONCURRENTLY") => "index creation blocks writes",
                      _ => null,
                  };
                  if (warning is not null)
                      result.Add($"{target}: {warning}");
              }
              return result;
          }
      }
    explain: |
      Удаление и переименование не опасны сами по себе — опасно выполнить их, пока работает версия кода, которая ещё обращается к старому имени. Такие изменения разносят на два релиза: сначала расширить схему, потом сжать.
```

```quiz
id: diff-task
type: code
lang: csharp
prompt: |
  Допишите `SchemaDiff.Compare` — упрощённый генератор миграции. `snapshot` и `model` — словари «таблица → список столбцов». Верните операции в таком порядке: `"CreateTable <t>"` для новых таблиц, затем `"AddColumn <t>.<c>"` для новых столбцов существующих таблиц, затем `"DropColumn <t>.<c>"` для пропавших столбцов существующих таблиц, затем `"DropTable <t>"` для удалённых таблиц. Внутри каждой группы — по алфавиту (`StringComparer.Ordinal`) полной строки операции. Для новых и удалённых таблиц столбцы отдельно не перечисляются.
starter: |
  public static class SchemaDiff
  {
      public static List<string> Compare(Dictionary<string, List<string>> snapshot, Dictionary<string, List<string>> model)
      {
      }
  }
tests: |
  var snapshot = new Dictionary<string, List<string>>
  {
      ["orders"] = new() { "id", "total", "comment" },
      ["customers"] = new() { "id", "name" },
      ["legacy"] = new() { "id" },
  };
  var model = new Dictionary<string, List<string>>
  {
      ["orders"] = new() { "id", "total", "note", "status" },
      ["customers"] = new() { "id", "name" },
      ["invoices"] = new() { "id", "order_id" },
      ["coupons"] = new() { "id" },
  };
  Assert.Equal(new List<string>
  {
      "CreateTable coupons",
      "CreateTable invoices",
      "AddColumn orders.note",
      "AddColumn orders.status",
      "DropColumn orders.comment",
      "DropTable legacy",
  }, SchemaDiff.Compare(snapshot, model));

  Assert.Equal(new List<string>(), SchemaDiff.Compare(model, model));
solution: |
  public static class SchemaDiff
  {
      public static List<string> Compare(Dictionary<string, List<string>> snapshot, Dictionary<string, List<string>> model)
      {
          var create = new List<string>();
          var add = new List<string>();
          var dropColumns = new List<string>();
          var dropTables = new List<string>();

          foreach (var (table, columns) in model)
          {
              if (!snapshot.TryGetValue(table, out var old))
              {
                  create.Add("CreateTable " + table);
                  continue;
              }
              foreach (var c in columns.Except(old)) add.Add($"AddColumn {table}.{c}");
              foreach (var c in old.Except(columns)) dropColumns.Add($"DropColumn {table}.{c}");
          }
          foreach (var table in snapshot.Keys.Where(t => !model.ContainsKey(t)))
              dropTables.Add("DropTable " + table);

          return new[] { create, add, dropColumns, dropTables }
              .SelectMany(g => g.OrderBy(s => s, StringComparer.Ordinal))
              .ToList();
      }
  }
explain: |
  Здесь видно, почему переименование превращается в удаление и добавление: при сравнении двух наборов `comment` просто исчез, а `note` появился, и связи между ними генератор не видит. Порядок операций тоже важен: таблицы создаются раньше, чем на них могут сослаться, а удаляются в самом конце.
variants:
  - prompt: |
      Допишите `HistoryCheck.Verify` — проверку согласованности базы и сборки перед развёртыванием. `all` — миграции в сборке, `applied` — записи таблицы истории. Сообщения по порядку: для каждой записи истории, которой нет в сборке, — `"Unknown applied migration <id>"` (в порядке `applied`); если какая-то неприменённая миграция идёт раньше (по `string.CompareOrdinal`) последней применённой — `"Out of order <id>"` для каждой такой (по возрастанию). Если всё хорошо — пустой список.
    starter: |
      public static class HistoryCheck
      {
          public static List<string> Verify(List<string> all, List<string> applied)
          {
          }
      }
    tests: |
      var all = new List<string> { "01_Initial", "02_AddStatus", "03_AddNote", "04_AddIndex" };
      Assert.Equal(new List<string>(), HistoryCheck.Verify(all, new List<string> { "01_Initial", "02_AddStatus" }));
      Assert.Equal(new List<string>(), HistoryCheck.Verify(all, new List<string>()));
      Assert.Equal(new List<string> { "Out of order 02_AddStatus" },
          HistoryCheck.Verify(all, new List<string> { "01_Initial", "03_AddNote" }));
      Assert.Equal(new List<string> { "Unknown applied migration 05_Hotfix", "Out of order 03_AddNote", "Out of order 04_AddIndex" },
          HistoryCheck.Verify(all, new List<string> { "01_Initial", "02_AddStatus", "05_Hotfix" }));
    solution: |
      public static class HistoryCheck
      {
          public static List<string> Verify(List<string> all, List<string> applied)
          {
              var result = new List<string>();
              var known = new HashSet<string>(all);
              foreach (var id in applied)
              {
                  if (!known.Contains(id))
                      result.Add("Unknown applied migration " + id);
              }

              if (applied.Count == 0)
                  return result;
              var lastApplied = applied.OrderBy(m => m, StringComparer.Ordinal).Last();
              var done = new HashSet<string>(applied);
              foreach (var id in all.OrderBy(m => m, StringComparer.Ordinal))
              {
                  if (!done.Contains(id) && string.CompareOrdinal(id, lastApplied) < 0)
                      result.Add("Out of order " + id);
              }
              return result;
          }
      }
    explain: |
      «Неизвестная» миграция значит, что базу обновляли из другой ветки или более новой версии. Миграция «не по порядку» обычно появляется после слияния веток: её отметка времени старше уже применённых, и она могла рассчитывать на другую схему. Оба случая стоит остановить до развёртывания.
```

::::

::::traps

- **Миграция сравнивает модель со снимком, а не с базой**: снимок коммитится вместе с миграциями.
- **Переименование генерируется как удаление + добавление** — данные теряются; правьте на `RenameColumn`.
- **NOT NULL без значения по умолчанию на заполненной таблице падает.**
- **Удаление и переименование ломают работающую версию** — expand / contract в два релиза.
- **`Migrate()` при старте нескольких экземпляров — гонка**; в production — скрипт или bundle.
- **`EnsureCreated` обходит миграции.**

::::

::::summary

```quiz
id: migrations-recall
type: recall
prompt: Как работают миграции EF Core и как их применять безопасно?
answer: |
  **Создание:** `dotnet ef migrations add Name` — сравнение модели со снимком (`ModelSnapshot`), класс с `Up`/`Down`, идентификатор с отметкой времени. Миграции и снимок — в репозиторий. `migrations remove` — удалить последнюю неприменённую.
  **Применение:** `database update` (все), `database update Name` (к цели, с откатом через `Down`), `0` — всё. История — таблица `__EFMigrationsHistory`.
  **Опасности:** переименование → Drop + Add (потеря данных) — исправить на `RenameColumn`; NOT NULL без default на заполненной таблице; данные — `migrationBuilder.Sql`. Expand/contract для развёртывания без простоя.
  **Production:** не `Migrate()` при старте нескольких экземпляров; `migrations script --idempotent` или `migrations bundle` отдельным шагом. `EnsureCreated` — только для тестов.
  **Командная работа:** конфликт снимка → пересоздать свою миграцию поверх основной ветки.
  **Middle:** `HasData`; блокировки `ALTER TABLE`, `CREATE INDEX CONCURRENTLY` с `suppressTransaction`; сжатие истории.
```

::::

::::test

```quiz
id: test-add-command
type: choice
part: "Как работают миграции"
prompt: Какая команда создаёт новую миграцию по изменениям модели?
options:
  - "dotnet ef migrations add <Имя>"
  - "dotnet ef database update"
  - "dotnet build --migrations"
  - "dotnet ef dbcontext scaffold"
answer: 0
explain: |
  `database update` применяет миграции, а `dbcontext scaffold` создаёт модель по существующей базе.
```

```quiz
id: test-snapshot-commit
type: choice
part: "Как работают миграции"
prompt: Разработчик закоммитил миграцию, но забыл файл ModelSnapshot. Что пойдёт не так?
options:
  - "У коллег следующая миграция сравнится со старым снимком и снова включит уже сделанные изменения"
  - "Ничего, снимок генерируется заново при сборке"
  - "Миграция не применится к базе"
  - "Удалится таблица истории"
answer: 0
explain: |
  Снимок — база для сравнения при создании следующей миграции. Без актуального снимка изменения посчитаются заново.
```

```quiz
id: test-update-target
type: choice
part: "Как работают миграции"
prompt: "Применены миграции Initial, AddStatus, AddNote. Что сделает dotnet ef database update AddStatus?"
options:
  - "Выполнит Down миграции AddNote"
  - "Выполнит Up миграции AddStatus ещё раз"
  - "Откатит все миграции"
  - "Ничего, AddStatus уже применена"
answer: 0
explain: |
  Команда приводит базу к состоянию после указанной миграции, откатывая все более поздние.
```

```quiz
id: test-remove
type: choice
part: "Как работают миграции"
prompt: Что делает dotnet ef migrations remove?
options:
  - "Удаляет последнюю миграцию из проекта, если она ещё не применена к базе, и откатывает снимок"
  - "Удаляет все миграции и базу"
  - "Откатывает последнюю миграцию в базе"
  - "Удаляет таблицу истории"
answer: 0
explain: |
  Применённую миграцию сначала откатывают в базе (`database update` к предыдущей), и только потом удаляют.
```

```quiz
id: test-order
type: choice
part: "Как работают миграции"
prompt: В каком порядке EF Core применяет неприменённые миграции?
options:
  - "По возрастанию идентификатора, который начинается с отметки времени"
  - "По алфавиту имени без отметки времени"
  - "В порядке изменения файлов на диске"
  - "В случайном порядке"
answer: 0
explain: |
  Отметка времени в начале имени делает порядок однозначным для всех.
```

```quiz
id: test-sql-in-migration
type: choice
part: "Опасные изменения"
prompt: Как в миграции заполнить новый столбец значениями из существующих данных?
options:
  - "migrationBuilder.Sql(\"UPDATE ...\") между добавлением столбца и включением NOT NULL"
  - "Это невозможно, миграции меняют только схему"
  - "Через HasData для каждой строки"
  - "Вручную в psql после развёртывания"
answer: 0
explain: |
  Миграция может выполнять произвольный SQL. Так изменения данных версионируются вместе со схемой.
```

```quiz
id: test-expand
type: choice
part: "Опасные изменения"
prompt: Как без простоя заменить столбец comment на note, если старая версия приложения ещё работает во время выкатки?
options:
  - "Добавить note, выкатить код, пишущий в оба и читающий note, перенести данные, следующим релизом удалить comment"
  - "Одной миграцией переименовать столбец"
  - "Удалить comment и сразу добавить note"
  - "Остановить приложение на время миграции — по-другому нельзя"
answer: 0
explain: |
  Это подход expand/contract: схема сначала расширяется (оба столбца), а сжимается, когда старый код больше не работает.
```

```quiz
id: test-loss-warning
type: choice
part: "Опасные изменения"
prompt: Какая операция в миграции может уничтожить данные?
options:
  - "DropColumn"
  - "AddColumn с nullable: true"
  - "CreateTable"
  - "CreateIndex"
answer: 0
explain: |
  Удаление столбца или таблицы и сужение типа уничтожают данные. Добавление — нет.
```

```quiz
id: test-ensure
type: choice
part: "Миграции в production"
prompt: Для интеграционных тестов нужна свежая база по текущей модели. Что из этого подходит, а в production не используется для развивающейся схемы?
options:
  - "Database.EnsureCreated()"
  - "dotnet ef migrations bundle"
  - "migrations script --idempotent"
  - "__EFMigrationsHistory"
answer: 0
explain: |
  `EnsureCreated` быстро создаёт схему без миграций, но к такой базе потом нельзя применять миграции.
```

```quiz
id: test-bundle
type: choice
part: "Миграции в production"
prompt: Что такое migrations bundle?
options:
  - "Исполняемый файл, который применяет миграции к базе — отдельный шаг развёртывания"
  - "Архив исходного кода миграций"
  - "Резервная копия базы"
  - "Набор тестов для миграций"
answer: 0
explain: |
  Bundle не требует SDK и исходников на сервере: его собирают в CI и запускают перед выкаткой новой версии.
```

```quiz
id: test-snapshot-conflict
type: choice
part: "Миграции в production"
prompt: После слияния веток конфликтует файл снимка модели — в обеих ветках добавили по миграции. Как обычно поступают?
options:
  - "Удаляют свою неприменённую миграцию и создают её заново поверх основной ветки"
  - "Удаляют снимок совсем"
  - "Оставляют обе версии снимка"
  - "Вручную правят __EFMigrationsHistory в production"
answer: 0
explain: |
  Пересозданная миграция учтёт изменения из основной ветки, а снимок станет согласованным.
```

```quiz
id: test-hasdata
type: choice
part: "Миграции в production"
level: middle
prompt: Справочник статусов задан через HasData. Значение одного статуса поменяли в коде. Что произойдёт?
options:
  - "Следующая миграция сгенерирует UpdateData для этой строки"
  - "Изменение применится при старте приложения само"
  - "Ничего, HasData работает только при создании базы"
  - "Будет ошибка сборки"
answer: 0
explain: |
  Начальные данные — часть модели, поэтому их изменения попадают в миграции так же, как изменения схемы.
```

```quiz
id: test-alter-lock
type: choice
part: "Миграции в production"
level: middle
prompt: Почему смену типа столбца в большой таблице PostgreSQL планируют осторожно?
options:
  - "ALTER TABLE берёт ACCESS EXCLUSIVE, а смена типа может переписать всю таблицу — запросы будут ждать всё это время"
  - "PostgreSQL не умеет менять тип столбца"
  - "Смена типа удаляет индексы навсегда"
  - "EF Core не генерирует такие миграции"
answer: 0
explain: |
  Пока таблица перезаписывается, её не могут читать и писать другие транзакции. Для больших таблиц делают новый столбец и переносят данные постепенно.
```

::::
