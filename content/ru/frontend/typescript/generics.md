---
id: fe.ts.generics
title: Обобщения и утилитные типы
level: junior
tracks: [frontend, fullstack]
minutes: 45
order: 2
requires: [fe.ts.basics]
quickCheck: [generic-infer, keyof-constraint, partial-pick, extends-constraint]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-any-first
type: choice
prompt: "Функция function first(items: any[]): any { return items[0]; }. Какой тип у const x = first([1, 2, 3])?"
options:
  - "any: информация о том, что в массиве числа, потерялась"
  - "number"
  - "number[]"
  - "unknown"
answer: 0
explain: |
  С `any` компилятор больше ничего не проверит, и `x.toUpperCase()` пройдёт без ошибки. Обобщения сохраняют связь между типом входа и выхода.
```

::::

::::part Обобщения

### Параметры типов

Обобщения в TypeScript работают как в C#: функция или тип получает **параметр типа**.

```typescript
function first<T>(items: T[]): T | undefined {
  return items[0];
}
const n = first([1, 2, 3]);   // T выведен: number, n: number | undefined
const s = first<string>([]);  // T указан явно
```

Чаще всего `T` выводится из аргументов, и указывать его не нужно.

### Обобщённые типы и интерфейсы

```typescript
interface ApiResponse<T> {
  data: T;
  error: string | null;
}
type Pair<A, B = A> = [A, B];  // параметр по умолчанию
const users: ApiResponse<User[]> = await load();
const p: Pair<number> = [1, 2];
```

Встроенные обобщённые типы: `Array<T>`, `Promise<T>`, `Map<K, V>`, `Set<T>`, `Record<K, V>`.

### Ограничения

Внутри обобщённой функции о `T` ничего не известно, поэтому нельзя обратиться к его свойствам. Ограничение `extends` говорит, что `T` обязан уметь:

```typescript
function longest<T extends { length: number }>(a: T, b: T): T {
  return a.length >= b.length ? a : b;  // length есть у любого подходящего T
}
longest("кот", "слон");                 // T: string
longest([1, 2], [3]);                   // T: number[]
longest(10, 20);                        // ошибка: у number нет length
```

Это аналог `where T : ...` в C#, но ограничение структурное: подходит любой тип с нужной формой.

### keyof и доступ по ключу

`keyof T` — объединение имён свойств `T`. `T[K]` — тип свойства `K`. Вместе они дают типобезопасный доступ по ключу:

```typescript
function getProp<T, K extends keyof T>(obj: T, key: K): T[K] {
  return obj[key];
}
const user = { id: 1, name: "Аня" };
getProp(user, "name");  // string
getProp(user, "nmae");  // ошибка: такого ключа нет
```

### Обобщённые классы

```typescript
class Stack<T> {
  #items: T[] = [];
  push(item: T) { this.#items.push(item); }
  pop(): T | undefined { return this.#items.pop(); }
}
```

В отличие от C#, обобщения **стираются**: во время работы нет `T`, нельзя написать `new T()` или проверить `x instanceof T`.

```quiz
id: generic-infer
type: choice
prompt: "Дано function wrap<T>(value: T): { value: T }. Какой тип у const w = wrap([\"a\", \"b\"])?"
options:
  - "{ value: string[] }"
  - "{ value: any }"
  - "{ value: T }"
  - "{ value: unknown }"
answer: 0
explain: |
  `T` выведен из аргумента — это `string[]`, и результат сохраняет эту информацию.
variants:
  - prompt: "Дано function last<T>(items: T[]): T | undefined. Какой тип у const x = last([1, 2, 3])?"
    options:
      - "number | undefined"
      - "number"
      - "any"
      - "number[]"
    explain: |
      `T` — `number`, а `undefined` добавлен в тип результата, потому что массив может быть пустым.
```

```quiz
id: extends-constraint
type: choice
prompt: "Дано function longest<T extends { length: number }>(a: T, b: T): T. Какой вызов не скомпилируется?"
options:
  - "longest(10, 20)"
  - "longest(\"кот\", \"слон\")"
  - "longest([1, 2], [3])"
  - "longest({ length: 1 }, { length: 2 })"
answer: 0
explain: |
  Ограничение требует свойство `length`. Оно есть у строк, массивов и у любого объекта такой формы, но не у чисел.
```

```quiz
id: generic-erased
type: choice
prompt: "Почему в TypeScript нельзя написать function create<T>(): T { return new T(); }?"
options:
  - "Типы стираются: во время работы T не существует, создать его нечем; конструктор передают аргументом"
  - "Нужно ограничение where T : new()"
  - "Обобщённые функции не могут возвращать значения"
  - "Можно, это корректный код"
answer: 0
explain: |
  В C# обобщения существуют во время работы, а в TypeScript — нет. Вместо этого пишут `create<T>(ctor: new () => T): T { return new ctor(); }`.
```

::::

::::part Утилитные типы и keyof

### Встроенные утилитные типы

Утилитные типы строят новые типы из существующих:

| Тип | Что получается |
|---|---|
| `Partial<T>` | все свойства необязательные |
| `Required<T>` | все свойства обязательные |
| `Readonly<T>` | все свойства `readonly` |
| `Pick<T, "a" \| "b">` | только указанные свойства |
| `Omit<T, "a">` | всё, кроме указанных |
| `Record<K, V>` | объект с ключами `K` и значениями `V` |
| `ReturnType<typeof f>` | тип результата функции |
| `Parameters<typeof f>` | кортеж типов параметров |
| `NonNullable<T>` | `T` без `null` и `undefined` |
| `Awaited<T>` | тип значения промиса |

Типичное применение:

```typescript
interface User { id: number; name: string; email: string; createdAt: Date }

type NewUser = Omit<User, "id" | "createdAt">;  // для формы создания
type UserPatch = Partial<Omit<User, "id">>;     // для PATCH-запроса
type UserPreview = Pick<User, "id" | "name">;   // для списка
type UsersById = Record<number, User>;          // словарь
```

Один исходный тип — и производные остаются согласованными: добавили поле в `User` — оно появилось в `NewUser` и `UserPatch`.

### typeof в позиции типа

`typeof значение` в аннотации даёт **тип** этого значения. Так тип выводят из кода, а не повторяют:

```typescript
const defaults = { theme: "light", pageSize: 20 };
type Settings = typeof defaults;          // { theme: string; pageSize: number }
type SettingKey = keyof typeof defaults;  // "theme" | "pageSize"
```

### Индексный доступ

```typescript
type UserName = User["name"];                        // string
type ItemOf<T> = T extends (infer I)[] ? I : never;  // тип элемента массива
```

:::level middle

### Отображённые типы

Утилитные типы написаны на самом TypeScript. **Отображённый тип** перебирает ключи:

```typescript
type MyPartial<T> = { [K in keyof T]?: T[K] };
type Nullable<T> = { [K in keyof T]: T[K] | null };
type Getters<T> = { [K in keyof T as `get${Capitalize<string & K>}`]: () => T[K] };
// Getters<{ name: string }> — { getName: () => string }
```

### Условные типы

`T extends U ? X : Y` — выбор типа по условию; `infer` достаёт часть типа:

```typescript
type IsString<T> = T extends string ? true : false;
type Unwrap<T> = T extends Promise<infer V> ? V : T;  // Unwrap<Promise<number>> — number
```

Условный тип над объединением применяется к каждому варианту отдельно: `NonNullable<string | null>` убирает `null`, потому что для `null` условие даёт `never`.

```quiz
id: mapped-type
type: choice
prompt: "Какой тип получится из type Flags<T> = { [K in keyof T]: boolean } для Flags<{ name: string; age: number }>?"
options:
  - "{ name: boolean; age: boolean }"
  - "{ name: string; age: number }"
  - "boolean[]"
  - "{ [key: string]: boolean }"
answer: 0
explain: |
  Отображённый тип перебирает ключи исходного типа и задаёт каждому свойству новый тип.
```

:::

```quiz
id: partial-pick
type: choice
prompt: "interface User { id: number; name: string; email: string }. Какой тип подходит для объекта изменений в PATCH-запросе, где id менять нельзя, а остальные поля необязательны?"
options:
  - "Partial<Omit<User, \"id\">>"
  - "Partial<User>"
  - "Omit<User, \"id\">"
  - "Pick<User, \"id\">"
answer: 0
explain: |
  `Omit` убирает `id`, `Partial` делает остальные поля необязательными. `Partial<User>` разрешил бы прислать `id`.
variants:
  - prompt: "interface User { id: number; name: string; email: string; password: string }. Какой тип описывает пользователя для ответа API без пароля?"
    options:
      - "Omit<User, \"password\">"
      - "Partial<User>"
      - "Pick<User, \"password\">"
      - "Required<User>"
    explain: |
      `Omit` убирает поле, и если по ошибке вернуть объект с паролем в литерале, сработает проверка лишних свойств.
```

```quiz
id: keyof-constraint
type: choice
prompt: "Дано function getProp<T, K extends keyof T>(obj: T, key: K): T[K] и const user = { id: 1, name: \"Аня\" }. Что верно?"
options:
  - "getProp(user, \"name\") имеет тип string, а getProp(user, \"nmae\") не компилируется"
  - "Оба вызова компилируются и возвращают any"
  - "getProp(user, \"name\") имеет тип string | number"
  - "Нельзя передать строку как ключ"
answer: 0
explain: |
  `K extends keyof T` разрешает только существующие ключи, а `T[K]` — тип именно этого свойства.
variants:
  - prompt: "Какой тип у keyof { id: number; name: string }?"
    options:
      - "\"id\" | \"name\""
      - "string"
      - "number | string"
      - "string[]"
    explain: |
      `keyof` даёт объединение литеральных типов имён свойств.
```

```quiz
id: record-type
type: choice
prompt: "Какой тип точнее описывает объект, в котором для каждого статуса заказа \"new\" | \"paid\" | \"shipped\" есть подпись-строка?"
options:
  - "Record<\"new\" | \"paid\" | \"shipped\", string>: компилятор потребует подпись для каждого статуса"
  - "Record<string, string>"
  - "string[]"
  - "{ [key: string]: any }"
answer: 0
explain: |
  Если добавить в объединение новый статус и забыть подпись, объект перестанет компилироваться. С `Record<string, string>` этого не заметить.
```

::::

::::part Типы на практике

### Типизация функций

```typescript
type Comparator<T> = (a: T, b: T) => number;
type Handler = (event: MouseEvent) => void;
const byName: Comparator<User> = (a, b) => a.name.localeCompare(b.name);  // параметры выведены
```

Колбэк, который ничего не возвращает, описывают `() => void`. Такой тип **разрешает** передать функцию, которая что-то возвращает — результат просто игнорируется: поэтому `items.forEach(x => list.push(x))` компилируется, хотя `push` возвращает число.

### Перегрузки

Несколько сигнатур для одной функции:

```typescript
function parse(value: string): number;
function parse(value: string[]): number[];
function parse(value: string | string[]) {
  return Array.isArray(value) ? value.map(Number) : Number(value);
}
const one = parse("1");          // number
const many = parse(["1", "2"]);  // number[]
```

Тело одно, а сигнатуры видны вызывающему. Часто проще обойтись объединением или обобщением.

### Типы для чужого JavaScript

Библиотеке на JavaScript типы описывают в файле `.d.ts` (только объявления, без кода). Для популярных библиотек они есть в пакетах `@types/имя` (`npm i -D @types/lodash`), многие библиотеки поставляют типы сами.

### tsconfig.json

```json
{
  "compilerOptions": {
    "strict": true,
    "target": "ES2022",
    "module": "ESNext",
    "noUncheckedIndexedAccess": true,
    "jsx": "react-jsx"
  }
}
```

`noUncheckedIndexedAccess` добавляет `undefined` к результату `arr[i]` и `obj[key]` по словарю: элемента может не быть.

### Где ставить типы

- Аннотировать параметры, возвращаемые значения публичных функций, пропсы компонентов, ответы API.
- Не аннотировать то, что выводится само: локальные переменные, параметры колбэков.
- Производные типы получать утилитами, а не копировать.
- Избегать `any`; для неизвестного — `unknown` и проверка; `as` — только когда вы действительно знаете больше компилятора.

```quiz
id: void-callback
type: choice
prompt: "Тип параметра — callback: () => void. Можно ли передать () => 42?"
options:
  - "Да: void в типе колбэка значит «результат не используется», а не «функция обязана ничего не возвращать»"
  - "Нет: функция возвращает number"
  - "Только с as"
  - "Да, но результат станет undefined"
answer: 0
explain: |
  Поэтому `items.forEach(x => list.push(x))` компилируется, хотя `push` возвращает новую длину массива.
```

```quiz
id: types-package
type: choice
prompt: "Подключили JavaScript-библиотеку, и TypeScript пишет «Could not find a declaration file for module». Что обычно делают?"
options:
  - "Ставят пакет с типами @types/<имя> или пишут свой .d.ts с объявлениями"
  - "Переписывают библиотеку на TypeScript"
  - "Отключают TypeScript"
  - "Удаляют node_modules"
answer: 0
explain: |
  Файлы `.d.ts` описывают типы кода, который написан на JavaScript.
```

```quiz
id: unchecked-index
type: choice
prompt: "Что меняет флаг noUncheckedIndexedAccess для const names: string[] = []; const first = names[0];?"
options:
  - "Тип first становится string | undefined, и компилятор требует проверить его перед использованием"
  - "Запрещает обращаться к массиву по индексу"
  - "Проверяет индекс во время работы"
  - "Ничего"
answer: 0
explain: |
  Без флага `first` считается `string`, хотя на самом деле там `undefined`.
```

::::

::::practice

```quiz
id: pick-task
type: code
lang: typescript
prompt: |
  Напишите типизированные помощники для объектов. `pick(obj, keys)` — новый объект только с указанными ключами (тип результата `Pick<T, K>`); `omit(obj, keys)` — новый объект без них (`Omit<T, K>`); `mapValues(obj, fn)` — новый объект с теми же ключами и значениями `fn(value, key)`; `indexBy(items, key)` — словарь `Record<string, T>` по значению свойства `key` (при повторе остаётся последний). Исходные объекты не меняются.
starter: |
  function pick<T extends object, K extends keyof T>(obj: T, keys: K[]): Pick<T, K> {
  }

  function omit<T extends object, K extends keyof T>(obj: T, keys: K[]): Omit<T, K> {
  }

  function mapValues<T, R>(obj: Record<string, T>, fn: (value: T, key: string) => R): Record<string, R> {
  }

  function indexBy<T, K extends keyof T>(items: T[], key: K): Record<string, T> {
  }
tests: |
  const user = { id: 1, name: "Аня", email: "a@a.ru", password: "secret" };
  assert.equal(pick(user, ["id", "name"]), { id: 1, name: "Аня" });
  assert.equal(omit(user, ["password"]), { id: 1, name: "Аня", email: "a@a.ru" });
  assert.equal(Object.keys(user).length, 4);
  assert.equal(mapValues({ a: 1, b: 2 }, (v, k) => k + v * 10), { a: "a10", b: "b20" });
  const products = [{ sku: "A1", price: 10 }, { sku: "B2", price: 20 }, { sku: "A1", price: 15 }];
  const bySku = indexBy(products, "sku");
  assert.equal(Object.keys(bySku), ["A1", "B2"]);
  assert.equal(bySku.A1.price, 15);
solution: |
  function pick<T extends object, K extends keyof T>(obj: T, keys: K[]): Pick<T, K> {
    const result = {} as Pick<T, K>;
    for (const key of keys) result[key] = obj[key];
    return result;
  }

  function omit<T extends object, K extends keyof T>(obj: T, keys: K[]): Omit<T, K> {
    const result = { ...obj };
    for (const key of keys) delete result[key];
    return result;
  }

  function mapValues<T, R>(obj: Record<string, T>, fn: (value: T, key: string) => R): Record<string, R> {
    const result: Record<string, R> = {};
    for (const [key, value] of Object.entries(obj)) result[key] = fn(value, key);
    return result;
  }

  function indexBy<T, K extends keyof T>(items: T[], key: K): Record<string, T> {
    const result: Record<string, T> = {};
    for (const item of items) result[String(item[key])] = item;
    return result;
  }
explain: |
  Сигнатуры делают помощники безопасными: `pick(user, ["nmae"])` не скомпилируется, а тип результата точно описывает, какие поля остались. Внутри иногда нужен `as`: компилятор не может доказать, что пустой объект после цикла станет `Pick<T, K>`, — это нормальное место для утверждения типа, потому что автор функции знает больше. `omit` копирует объект, прежде чем удалять ключи, иначе изменился бы исходный.
variants:
  - prompt: |
      Напишите простое хранилище состояния, как в небольших библиотеках управления состоянием. `createStore(initial)` возвращает `getState()` (текущее состояние), `setState(patch)` — `patch` это `Partial<S>` или функция `(state) => Partial<S>`; новое состояние — новый объект `{ ...state, ...patch }`; подписчики вызываются с `(state, prev)`, только если хотя бы одно значение из `patch` отличается (`Object.is`); `subscribe(listener)` возвращает функцию отписки.
    starter: |
      type Listener<S> = (state: S, prev: S) => void;

      function createStore<S extends object>(initial: S) {
        return {
          getState(): S {
          },
          setState(patch: Partial<S> | ((state: S) => Partial<S>)): void {
          },
          subscribe(listener: Listener<S>): () => void {
          },
        };
      }
    tests: |
      const store = createStore({ count: 0, user: "Аня" });
      const calls: string[] = [];
      const unsubscribe = store.subscribe((state, prev) => calls.push(`${prev.count}->${state.count}`));
      const before = store.getState();
      store.setState({ count: 1 });
      assert.ok(store.getState() !== before);
      assert.equal(before.count, 0);
      store.setState(s => ({ count: s.count + 1 }));
      store.setState({ user: "Аня" });
      store.setState({ count: 2 });
      assert.equal(calls, ["0->1", "1->2"]);
      unsubscribe();
      store.setState({ count: 5 });
      assert.equal(calls.length, 2);
      assert.equal(store.getState(), { count: 5, user: "Аня" });
    solution: |
      type Listener<S> = (state: S, prev: S) => void;

      function createStore<S extends object>(initial: S) {
        let state = initial;
        const listeners = new Set<Listener<S>>();
        return {
          getState(): S {
            return state;
          },
          setState(patch: Partial<S> | ((state: S) => Partial<S>)): void {
            const changes = typeof patch === "function" ? patch(state) : patch;
            const changed = (Object.keys(changes) as (keyof S)[]).some(key => !Object.is(changes[key], state[key]));
            if (!changed) return;
            const prev = state;
            state = { ...state, ...changes };
            for (const listener of listeners) listener(state, prev);
          },
          subscribe(listener: Listener<S>): () => void {
            listeners.add(listener);
            return () => {
              listeners.delete(listener);
            };
          },
        };
      }
    explain: |
      Новый объект при каждом изменении — то, на что опираются React и подобные библиотеки: изменение определяется сравнением ссылок, а старое состояние остаётся нетронутым (`before.count` по-прежнему 0). Тип `S` выводится из начального значения, поэтому `setState({ cnt: 1 })` не скомпилируется. Функциональная форма `setState(s => ...)` нужна, когда новое значение зависит от текущего.
```

```quiz
id: repo-task
type: code
lang: typescript
prompt: |
  Напишите обобщённый класс `Repository<T extends { id: number }>` — хранилище в памяти. `add(item)` принимает объект без `id`, присваивает `id` по порядку с 1 и возвращает сохранённый объект; `get(id)` — объект или `undefined`; `update(id, patch)` — частичное обновление без права менять `id`, возвращает обновлённый объект, для отсутствующего `id` бросает `Error("Не найдено: <id>")`; `remove(id)` — `true`, если удалён; `find(predicate?)` — массив подходящих (без предиката — все) в порядке добавления; геттер `count`. Наружу отдаются **копии**: изменение полученного объекта не меняет хранилище.
starter: |
  class Repository<T extends { id: number }> {
    add(item: Omit<T, "id">): T {
    }

    get(id: number): T | undefined {
    }

    update(id: number, patch: Partial<Omit<T, "id">>): T {
    }

    remove(id: number): boolean {
    }

    find(predicate?: (item: T) => boolean): T[] {
    }

    get count(): number {
    }
  }
tests: |
  interface Task { id: number; title: string; done: boolean }
  const repo = new Repository<Task>();
  const a = repo.add({ title: "Купить чай", done: false });
  repo.add({ title: "Написать тесты", done: false });
  assert.equal(a, { id: 1, title: "Купить чай", done: false });
  assert.equal(repo.update(2, { done: true }), { id: 2, title: "Написать тесты", done: true });
  assert.equal(repo.find(t => !t.done).map(t => t.title), ["Купить чай"]);
  a.title = "Изменено снаружи";
  repo.get(1)!.done = true;
  assert.equal(repo.get(1), { id: 1, title: "Купить чай", done: false });
  assert.throws(() => repo.update(99, { done: true }), "Не найдено: 99");
  assert.ok(repo.remove(1));
  assert.notOk(repo.remove(1));
  assert.equal(repo.add({ title: "Ещё", done: false }).id, 3);
  assert.equal([repo.count, repo.find().map(t => t.id)], [2, [2, 3]]);
solution: |
  class Repository<T extends { id: number }> {
    #items = new Map<number, T>();
    #nextId = 1;

    add(item: Omit<T, "id">): T {
      const stored = { ...item, id: this.#nextId++ } as T;
      this.#items.set(stored.id, stored);
      return { ...stored };
    }

    get(id: number): T | undefined {
      const item = this.#items.get(id);
      return item && { ...item };
    }

    update(id: number, patch: Partial<Omit<T, "id">>): T {
      const item = this.#items.get(id);
      if (!item) throw new Error(`Не найдено: ${id}`);
      const updated = { ...item, ...patch, id } as T;
      this.#items.set(id, updated);
      return { ...updated };
    }

    remove(id: number): boolean {
      return this.#items.delete(id);
    }

    find(predicate: (item: T) => boolean = () => true): T[] {
      return [...this.#items.values()].filter(predicate).map(item => ({ ...item }));
    }

    get count(): number {
      return this.#items.size;
    }
  }
explain: |
  Ограничение `T extends { id: number }` гарантирует, что у любого хранимого типа есть `id`, а `Omit<T, "id">` в `add` и `Partial<Omit<T, "id">>` в `update` не дают задать или поменять `id` снаружи. Это тот же репозиторий, что в C#, только обобщение стирается: внутри нельзя узнать, какой `T` передали. Копии защищают хранилище от случайного изменения снаружи; копирование поверхностное, для вложенных объектов понадобилось бы глубокое.
variants:
  - prompt: |
      Напишите простую проверку данных по схеме. Схема — объект «поле → тип»: `"string"`, `"number"`, `"boolean"`, а с `?` в конце (`"string?"`) поле необязательное. `validate(schema, data)` возвращает `{ ok: true, value }` или `{ ok: false, errors }`. Ошибки по порядку: сначала поля схемы в её порядке — `"<поле>: обязательное поле"`, если поля нет (или оно `undefined`) и оно обязательное; `"<поле>: ожидался тип <тип>"`, если тип не совпал (`number` должен быть конечным числом); затем лишние поля данных в их порядке — `"<поле>: лишнее поле"`. Если `data` не объект (или `null`, или массив) — `["ожидался объект"]`.
    starter: |
      type FieldType = "string" | "number" | "boolean" | "string?" | "number?" | "boolean?";
      type Schema = Record<string, FieldType>;
      type Validated = { ok: true; value: Record<string, unknown> } | { ok: false; errors: string[] };

      function validate(schema: Schema, data: unknown): Validated {
      }
    tests: |
      const schema: Schema = { name: "string", age: "number", admin: "boolean?", email: "string?" };
      assert.equal(validate(schema, { name: "Аня", age: 30 }), { ok: true, value: { name: "Аня", age: 30 } });
      assert.equal(validate(schema, { name: "Аня", age: 30, admin: true }).ok, true);
      assert.equal(validate(schema, { age: "30", admin: "yes", role: "x" }), {
        ok: false,
        errors: ["name: обязательное поле", "age: ожидался тип number", "admin: ожидался тип boolean", "role: лишнее поле"],
      });
      assert.equal(validate(schema, { name: "Аня", age: Infinity }), { ok: false, errors: ["age: ожидался тип number"] });
      assert.equal(validate(schema, null), { ok: false, errors: ["ожидался объект"] });
      assert.equal(validate(schema, [1, 2]), { ok: false, errors: ["ожидался объект"] });
    solution: |
      type FieldType = "string" | "number" | "boolean" | "string?" | "number?" | "boolean?";
      type Schema = Record<string, FieldType>;
      type Validated = { ok: true; value: Record<string, unknown> } | { ok: false; errors: string[] };

      function validate(schema: Schema, data: unknown): Validated {
        if (typeof data !== "object" || data === null || Array.isArray(data)) {
          return { ok: false, errors: ["ожидался объект"] };
        }
        const record = data as Record<string, unknown>;
        const errors: string[] = [];
        for (const [field, spec] of Object.entries(schema)) {
          const optional = spec.endsWith("?");
          const type = optional ? spec.slice(0, -1) : spec;
          const value = record[field];
          if (value === undefined) {
            if (!optional) errors.push(`${field}: обязательное поле`);
            continue;
          }
          const fits = type === "number" ? typeof value === "number" && Number.isFinite(value) : typeof value === type;
          if (!fits) errors.push(`${field}: ожидался тип ${type}`);
        }
        for (const field of Object.keys(record)) {
          if (!(field in schema)) errors.push(`${field}: лишнее поле`);
        }
        return errors.length === 0 ? { ok: true, value: record } : { ok: false, errors };
      }
    explain: |
      Так устроены библиотеки валидации вроде Zod: схема описывает форму данных, проверка идёт во время работы, а результат — размеченное объединение. В настоящих библиотеках из схемы ещё и выводится тип через отображённые и условные типы, поэтому правило не нужно писать дважды — и как тип, и как проверку.
```

::::

::::traps

- **Обобщения стираются**: нельзя `new T()` и `instanceof T`.
- **Внутри обобщения о `T` ничего не известно** — нужно ограничение `extends`.
- **`keyof T` — объединение имён**, `T[K]` — тип свойства.
- **`Partial<User>` разрешает менять `id`** — сначала `Omit`.
- **`Record<string, V>` не ловит опечатки в ключах**, объединение ключей — ловит.
- **`() => void` разрешает функции с результатом.**
- **`arr[i]` без `noUncheckedIndexedAccess` не включает `undefined`.**
- **Производные типы получать утилитами**, а не копировать.

::::

::::summary

```quiz
id: ts-generics-recall
type: recall
prompt: Что нужно знать об обобщениях и утилитных типах TypeScript?
answer: |
  **Обобщения:** параметры типов у функций, интерфейсов, классов; вывод T из аргументов; параметры по умолчанию; ограничения T extends { ... } (структурные); keyof T и T[K] для доступа по ключу; стираются — нет new T() и instanceof T.
  **Утилитные типы:** Partial, Required, Readonly, Pick, Omit, Record, ReturnType, Parameters, NonNullable, Awaited; производные типы от одного исходного (NewUser, UserPatch); typeof значения и keyof typeof; индексный доступ User["name"].
  **На практике:** типы функций и колбэков (() => void разрешает результат), перегрузки, .d.ts и @types, tsconfig (strict, noUncheckedIndexedAccess, jsx); аннотировать границы, остальное выводить; as — только когда знаете больше компилятора.
  **Middle:** отображённые типы { [K in keyof T]: ... } и переименование ключей через as, условные типы и infer, распределение по объединению.
```

::::

::::test

```quiz
id: test-explicit-t
type: choice
part: "Обобщения"
prompt: "Когда параметр типа нужно указывать явно, как в first<string>([])?"
options:
  - "Когда его нельзя вывести из аргументов, например из пустого массива"
  - "Всегда"
  - "Никогда, это ошибка"
  - "Только для классов"
answer: 0
explain: |
  Из `[]` компилятор не узнает тип элементов, поэтому его указывают явно.
```

```quiz
id: test-generic-default
type: choice
part: "Обобщения"
prompt: "Что означает B = A в type Pair<A, B = A> = [A, B]?"
options:
  - "Если B не указан, он равен A: Pair<number> — это [number, number]"
  - "B всегда равен A"
  - "A и B должны совпадать"
  - "Это присваивание значения"
answer: 0
explain: |
  Параметры типа по умолчанию работают как значения по умолчанию у параметров функции.
```

```quiz
id: test-constraint-access
type: choice
part: "Обобщения"
prompt: "Почему в function show<T>(item: T) { return item.name; } ошибка компиляции?"
options:
  - "О T ничего не известно, у него может не быть name; нужно ограничение T extends { name: string }"
  - "Обобщённые функции не могут читать свойства"
  - "Нужно указать тип возвращаемого значения"
  - "Ошибки нет"
answer: 0
explain: |
  Ограничение сообщает компилятору, что гарантированно есть у `T`.
```

```quiz
id: test-generic-class
type: choice
part: "Обобщения"
prompt: "Дан класс Stack<T> с методом push(item: T). Что не скомпилируется?"
options:
  - "const s = new Stack<number>(); s.push(\"1\");"
  - "const s = new Stack<number>(); s.push(1);"
  - "const s = new Stack<string>(); s.push(\"1\");"
  - "const s = new Stack<number | string>(); s.push(\"1\");"
answer: 0
explain: |
  `Stack<number>` принимает только числа.
```

```quiz
id: test-omit
type: choice
part: "Утилитные типы и keyof"
prompt: "Какие свойства у Omit<{ id: number; name: string; email: string }, \"id\" | \"email\">?"
options:
  - "Только name"
  - "id и email"
  - "Все три, необязательные"
  - "Ни одного"
answer: 0
explain: |
  `Omit` убирает перечисленные ключи, `Pick` — оставляет только их.
```

```quiz
id: test-returntype
type: choice
part: "Утилитные типы и keyof"
prompt: "Какой тип у ReturnType<typeof makeUser>, если function makeUser() { return { id: 1, name: \"Аня\" }; }?"
options:
  - "{ id: number; name: string }"
  - "Function"
  - "any"
  - "typeof makeUser"
answer: 0
explain: |
  `typeof makeUser` — тип функции, а `ReturnType` достаёт из него тип результата.
```

```quiz
id: test-typeof-type
type: choice
part: "Утилитные типы и keyof"
prompt: "Какой тип у keyof typeof config, если const config = { host: \"localhost\", port: 5432 }?"
options:
  - "\"host\" | \"port\""
  - "string"
  - "{ host: string; port: number }"
  - "\"localhost\" | 5432"
answer: 0
explain: |
  `typeof config` — тип объекта, `keyof` — объединение его ключей.
```

```quiz
id: test-readonly-util
type: choice
part: "Утилитные типы и keyof"
prompt: "Что запрещает Readonly<User>?"
options:
  - "Присваивать свойствам объекта новые значения (только верхний уровень)"
  - "Читать свойства"
  - "Передавать объект в функции"
  - "Изменять вложенные объекты"
answer: 0
explain: |
  Как и `Object.freeze`, `Readonly` действует только на верхний уровень, но, в отличие от него, только при компиляции.
```

```quiz
id: test-awaited
type: choice
part: "Утилитные типы и keyof"
prompt: "Какой тип у Awaited<ReturnType<typeof loadUser>>, если async function loadUser(): Promise<User>?"
options:
  - "User"
  - "Promise<User>"
  - "Promise<Promise<User>>"
  - "unknown"
answer: 0
explain: |
  `ReturnType` даёт `Promise<User>`, `Awaited` — тип значения промиса.
```

```quiz
id: test-overloads
type: choice
part: "Типы на практике"
prompt: "Зачем функции parse нужны перегрузки parse(value: string): number и parse(value: string[]): number[]?"
options:
  - "Тип результата зависит от аргумента: для строки — число, для массива — массив чисел"
  - "Чтобы было два разных тела функции"
  - "Перегрузки ускоряют выполнение"
  - "Без них функция не принимает массивы"
answer: 0
explain: |
  С одной сигнатурой `string | string[]` → `number | number[]` вызывающему пришлось бы сужать результат вручную.
```

```quiz
id: test-dts
type: choice
part: "Типы на практике"
prompt: "Что содержит файл .d.ts?"
options:
  - "Только объявления типов, без исполняемого кода"
  - "Скомпилированный JavaScript"
  - "Тесты"
  - "Настройки компилятора"
answer: 0
explain: |
  Через `.d.ts` TypeScript узнаёт типы библиотек на JavaScript.
```

```quiz
id: test-where-annotate
type: choice
part: "Типы на практике"
prompt: "Где аннотация типа обычно лишняя?"
options:
  - "У локальной переменной const total = items.length"
  - "У параметров экспортируемой функции"
  - "У пропсов компонента"
  - "У ответа API"
answer: 0
explain: |
  Тип локальной переменной выводится сам, а на границах модулей аннотации служат документацией и защитой.
```

```quiz
id: test-conditional
type: choice
part: "Типы на практике"
level: middle
prompt: "Какой тип у Unwrap<Promise<number[]>>, если type Unwrap<T> = T extends Promise<infer V> ? V : T?"
options:
  - "number[]"
  - "Promise<number[]>"
  - "number"
  - "never"
answer: 0
explain: |
  `infer V` достаёт тип значения промиса; для не-промисов тип возвращается как есть.
```

```quiz
id: test-mapped-optional
type: choice
part: "Типы на практике"
level: middle
prompt: "Какому встроенному типу равен type X<T> = { [K in keyof T]?: T[K] }?"
options:
  - "Partial<T>"
  - "Required<T>"
  - "Readonly<T>"
  - "Record<keyof T, T>"
answer: 0
explain: |
  Утилитные типы написаны на самом TypeScript как отображённые типы.
```

::::
