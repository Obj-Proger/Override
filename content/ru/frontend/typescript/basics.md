---
id: fe.ts.basics
title: TypeScript, типы и сужение
level: junior
tracks: [frontend, fullstack]
minutes: 45
order: 1
requires: [fe.js.browser]
quickCheck: [excess-property, unknown-vs-any, narrowing-union, as-no-convert]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-typo
type: choice
prompt: "В JavaScript-проекте написано user.adress.city вместо user.address.city. Когда обнаружится ошибка?"
options:
  - "Только во время работы, когда код выполнится: TypeError, что нельзя прочитать city у undefined"
  - "При сохранении файла"
  - "Браузер исправит опечатку сам"
  - "Никогда, код просто вернёт пустую строку"
answer: 0
explain: |
  JavaScript не знает форму объектов заранее. TypeScript описывает её типами и показывает такую ошибку ещё в редакторе.
```

::::

::::part Зачем типы и базовые типы

### Что такое TypeScript

**TypeScript** — JavaScript с типами. Компилятор `tsc` проверяет типы и превращает код в обычный JavaScript: **типы стираются** и во время работы не существуют. Отсюда главное:

- ошибки типов видны **до запуска** — в редакторе и при сборке;
- в работающей программе типов нет: TypeScript не проверяет данные, пришедшие с сервера, — это нужно делать самим;
- любой корректный JavaScript почти всегда корректный TypeScript, поэтому переходить можно постепенно.

> Задачи на этом сайте запускаются так же: типы убираются, и код выполняется как JavaScript. **Типы при этом не проверяются** — тесты проверяют поведение.

### Аннотации и вывод типов

```typescript
let count: number = 0;
let title = "Заказ";                             // тип выведен: string
const status = "new";                            // тип — литерал "new": const не меняется
function total(prices: number[]): number {
  return prices.reduce((sum, p) => sum + p, 0);  // параметры колбэка выведены
}
```

Аннотировать нужно параметры функций и публичные границы (то, что видят другие модули). Внутри функции компилятор обычно выводит типы сам, как `var` в C#.

### Базовые типы

| Тип | Пример |
|---|---|
| `string`, `number`, `boolean`, `bigint` | `let age: number = 30` |
| `null`, `undefined` | отдельные типы |
| массив | `number[]` или `Array<number>` |
| кортеж | `[string, number]` — фиксированная длина и типы позиций |
| литеральный тип | `"asc" \| "desc"`, `404` |
| `any` | отключает проверку |
| `unknown` | «что угодно, но сначала проверь» |
| `void` | функция ничего не возвращает |
| `never` | значения не бывает (функция всегда бросает исключение) |

Числовых типов, как в C#, нет: `number` — всегда дробное с двойной точностью.

### any и unknown

`any` выключает проверку типов: с таким значением можно делать что угодно, и ошибки снова всплывут только во время работы. `unknown` безопасен: прежде чем пользоваться значением, его нужно **проверить** (`typeof`, `instanceof`, своя проверка).

```typescript
function parse(json: string): unknown {
  return JSON.parse(json);
}
const data = parse('{"name":"Аня"}');
data.name;                 // ошибка: data — unknown
if (typeof data === "object" && data !== null && "name" in data) {
  console.log(data.name);  // после проверок можно
}
```

Данные извне (ответ сервера, `localStorage`, `JSON.parse`) честнее типизировать как `unknown`.

### strict

В `tsconfig.json` включают `"strict": true`. Самое важное в нём — `strictNullChecks`: `null` и `undefined` не входят в другие типы, и `string` не может оказаться `null`. Если значение может отсутствовать, это пишут явно: `string | null`. Это то же, что nullable reference types в C#.

```quiz
id: unknown-vs-any
type: choice
prompt: Чем unknown отличается от any?
options:
  - "С any можно делать что угодно без проверок; unknown требует сначала сузить тип проверкой"
  - "unknown быстрее работает"
  - "any нельзя присвоить переменной"
  - "Ничем, это синонимы"
answer: 0
explain: |
  `any` отключает проверку, `unknown` заставляет её сделать. Для данных извне выбирают `unknown`.
variants:
  - prompt: "Переменная value: any = \"текст\". Компилятор пропустит value.foo.bar(). Что будет при запуске?"
    options:
      - "TypeError: у undefined нет свойства bar — any спрятал ошибку до запуска"
      - "Вернётся undefined"
      - "Компилятор добавит проверку"
      - "Ничего не произойдёт"
    explain: |
      `any` не делает код безопаснее: он просто убирает проверку.
```

```quiz
id: types-erased
type: choice
prompt: "Сервер вернул {\"age\": \"30\"}, а в коде const user = (await res.json()) as { age: number }. Что будет в user.age во время работы?"
options:
  - "Строка \"30\": as ничего не проверяет и не преобразует, типы во время работы не существуют"
  - "Число 30: as преобразует значение"
  - "Исключение: тип не совпал"
  - "undefined"
answer: 0
explain: |
  Утверждение типа только говорит компилятору «поверь мне». Данные с сервера проверяют вручную или библиотекой валидации.
```

```quiz
id: as-no-convert
type: output
lang: typescript
prompt: Что выведет код?
code: |
  const input: unknown = "5";
  const n = input as number;
  console.log(n + 1, typeof n);
answer: "51 string"
explain: |
  `as` стирается при компиляции и не меняет значение: это по-прежнему строка "5", и `+` склеивает строки. Преобразуют явно: `Number(input)`.
variants:
  - code: |
      const value: unknown = "42";
      const asNumber = value as number;
      const converted = Number(value);
      console.log(asNumber === 42, converted === 42);
    answer: "false true"
    explain: |
      `as` меняет только тип для компилятора, а `Number(...)` действительно преобразует значение.
```

::::

::::part Объекты, интерфейсы и объединения

### Типы объектов

```typescript
interface User {
  id: number;
  name: string;
  email?: string;            // необязательное: string | undefined
  readonly createdAt: Date;  // нельзя присвоить после создания
}

type Point = { x: number; y: number };  // псевдоним типа — то же самое для объектов
```

`interface` и `type` для объектов почти взаимозаменяемы. Различия:

- `type` может описать что угодно: объединение, кортеж, функцию (`type Id = string | number`);
- `interface` можно **дополнять** повторным объявлением и расширять через `extends`;
- в команде обычно выбирают одно правило: `interface` для объектов, `type` для остального.

### Структурная типизация

В C# совместимость типов определяется именем: класс должен явно реализовать интерфейс. В TypeScript — **формой**: объект подходит, если у него есть нужные свойства нужных типов, неважно, как он создан.

```typescript
interface Named { name: string }
const product = { name: "Чай", price: 100 };
const n: Named = product;  // можно: у product есть name
```

Исключение — **проверка лишних свойств**: если сразу присвоить **литерал объекта** с лишним свойством, это ошибка, потому что это почти всегда опечатка.

```typescript
const n2: Named = { name: "Чай", price: 100 };  // ошибка: price нет в Named
```

### Объединения и пересечения

- **Объединение** `A | B` — значение одного из типов: `string | number`, `"light" | "dark"`.
- **Пересечение** `A & B` — значение, у которого есть всё из обоих: `User & { role: string }`.

Объединения литералов часто заменяют `enum`:

```typescript
type Status = "new" | "paid" | "shipped";
function canCancel(status: Status) { return status !== "shipped"; }
canCancel("payed");  // ошибка: опечатка поймана
```

### enum

```typescript
enum Role { Admin = "admin", User = "user" }  // строковый enum
enum Direction { Up, Down }                   // числовой: Up = 0, Down = 1
```

`enum`, в отличие от остальных типов, **существует во время работы** — компилируется в объект. У числового enum есть обратное отображение: `Direction[0] === "Up"`. Многие команды предпочитают объединения литералов: они проще и полностью стираются.

```quiz
id: excess-property
type: choice
prompt: "Даны interface Point { x: number; y: number } и const raw = { x: 1, y: 2, z: 3 }. Какая строка вызовет ошибку компиляции?"
options:
  - "const b: Point = { x: 1, y: 2, z: 3 };"
  - "const a: Point = raw;"
  - "Обе"
  - "Ни одна"
answer: 0
explain: |
  Совместимость структурная, поэтому `raw` с лишним `z` подходит. Но для литерала объекта, присвоенного сразу, работает проверка лишних свойств: лишнее поле в литерале почти всегда опечатка.
variants:
  - prompt: "Даны interface Named { name: string } и class Product { constructor(public name: string, public price: number) {} }. Можно ли написать const n: Named = new Product(\"Чай\", 100)?"
    options:
      - "Можно: совместимость определяется формой, а у Product есть name: string"
      - "Нельзя: Product не реализует Named явно"
      - "Нельзя: у Product лишнее свойство price"
      - "Можно, только с as Named"
    explain: |
      Объявлять `implements Named` не обязательно: важна форма. Проверка лишних свойств касается только литералов объектов.
```

```quiz
id: enum-runtime
type: output
lang: typescript
prompt: Что выведет код?
code: |
  enum Direction { Up, Down, Left = 10, Right }
  console.log(Direction.Down, Direction.Right, Direction[0]);
answer: "1 11 Up"
explain: |
  Числовой enum нумеруется с 0, после явного значения нумерация продолжается с него. У числового enum есть обратное отображение: по числу можно получить имя.
```

```quiz
id: interface-vs-type
type: choice
prompt: Что можно выразить через type, но нельзя через interface?
options:
  - "Объединение, например type Id = string | number"
  - "Объект с необязательными свойствами"
  - "Объект с методами"
  - "Наследование от другого объекта"
answer: 0
explain: |
  `interface` описывает только объекты (и функции), а `type` — псевдоним для любого типа, в том числе объединений и кортежей.
```

::::

::::part Сужение типов

### Сужение

Значение типа `string | number` нельзя сразу использовать как строку. Компилятор **сужает** тип по проверкам в коде:

```typescript
function format(value: string | number) {
  if (typeof value === "string") {
    return value.toUpperCase();  // здесь value: string
  }
  return value.toFixed(2);       // здесь value: number
}
```

Что сужает тип:

- `typeof x === "string"` — для примитивов;
- `x instanceof Date` — для классов;
- `"email" in x` — есть ли свойство;
- `x === null`, `if (x)` — отсекают `null` и `undefined`;
- сравнение с литералом: `if (status === "paid")`.

### Размеченные объединения

Самый полезный приём: у каждого варианта есть общее поле-**метка** с литеральным типом.

```typescript
type Shape =
  | { kind: "circle"; radius: number }
  | { kind: "rect"; width: number; height: number };

function area(shape: Shape): number {
  switch (shape.kind) {
    case "circle": return Math.PI * shape.radius ** 2;  // здесь shape — круг
    case "rect":   return shape.width * shape.height;   // здесь — прямоугольник
  }
}
```

Так описывают состояния запроса (`{ status: "loading" } | { status: "success"; data: T } | { status: "error"; error: string }`), действия редьюсера и ответы API.

### Проверка полноты через never

Если в объединение добавят вариант, а `switch` забудут обновить, компилятор может подсказать:

```typescript
function assertNever(value: never): never {
  throw new Error("Неизвестный вариант: " + JSON.stringify(value));
}
// в switch: default: return assertNever(shape);
```

Когда все варианты разобраны, в `default` остаётся тип `never`. Появился новый вариант — тип уже не `never`, и вызов не скомпилируется.

### Свои проверки типов

Функция с возвращаемым типом `value is User` — **предикат типа**: после `if (isUser(x))` компилятор считает `x` типом `User`.

```typescript
function isUser(value: unknown): value is User {
  return typeof value === "object" && value !== null
    && typeof (value as User).id === "number"
    && typeof (value as User).name === "string";
}
```

Компилятор верит предикату на слово: если проверка написана неверно, типы будут врать.

### Операторы ?. и !

- `user?.address?.city` — **опциональная цепочка**: `undefined`, если что-то по пути `null` или `undefined`;
- `user!.name` — «**я уверен, что не null**»: просто убирает `null` из типа, ничего не проверяя. Злоупотреблять им — то же, что `any`.

:::level middle

### Вывод литеральных типов и as const

```typescript
const config = { mode: "dark" };           // mode: string
const fixed = { mode: "dark" } as const;   // mode: "dark", и объект readonly
const roles = ["admin", "user"] as const;  // readonly ["admin", "user"]
type Role = typeof roles[number];          // "admin" | "user"
```

`as const` фиксирует литеральные типы и делает всё `readonly`. Так из массива значений получают тип-объединение без повторения.

### satisfies

`satisfies` проверяет, что значение подходит под тип, но **не расширяет** выведенный тип:

```typescript
const routes = { home: "/", cart: "/cart" } satisfies Record<string, string>;
routes.cart;  // известно, что свойство есть
```

С аннотацией `: Record<string, string>` информация о конкретных ключах потерялась бы.

```quiz
id: as-const
type: choice
prompt: "Какой тип у Mode в коде const modes = [\"light\", \"dark\"] as const; type Mode = typeof modes[number];?"
options:
  - "\"light\" | \"dark\""
  - "string"
  - "string[]"
  - "readonly string[]"
answer: 0
explain: |
  `as const` сохраняет литералы, а `typeof modes[number]` — тип элемента массива, то есть объединение литералов.
```

:::

```quiz
id: narrowing-union
type: choice
prompt: "В функции format(value: string | number) первая строка — return value.toUpperCase(). Что скажет компилятор?"
options:
  - "Ошибка: у number нет toUpperCase; сначала нужно сузить тип проверкой typeof value === \"string\""
  - "Всё нормально: компилятор вызовет метод, если это строка"
  - "Ошибка во время работы, компилятор пропустит"
  - "Компилятор превратит число в строку"
answer: 0
explain: |
  У объединения можно вызывать только то, что есть у всех вариантов. После проверки `typeof` тип внутри ветки сужается.
variants:
  - prompt: "Тип type State = { status: \"loading\" } | { status: \"done\"; data: string[] }. Когда можно обратиться к state.data?"
    options:
      - "После проверки state.status === \"done\": метка сужает объединение до варианта с data"
      - "Всегда"
      - "Только через state!.data"
      - "Никогда"
    explain: |
      Это размеченное объединение: общее поле с литеральным типом позволяет компилятору понять, какой вариант перед ним.
```

```quiz
id: non-null
type: choice
prompt: "Что делает восклицательный знак в document.querySelector(\"#app\")!.textContent = \"hi\"?"
options:
  - "Убирает null из типа для компилятора; во время работы ничего не проверяет, и если элемента нет, будет TypeError"
  - "Проверяет, что элемент есть, и пропускает строку, если его нет"
  - "Создаёт элемент, если его нет"
  - "Делает textContent обязательным"
answer: 0
explain: |
  `!` — обещание компилятору. Безопаснее проверить: `const app = document.querySelector("#app"); if (app) app.textContent = "hi";`.
```

::::

::::practice

```quiz
id: shape-task
type: code
lang: typescript
prompt: |
  Дан размеченный тип `Shape`: круг `{ kind: "circle", radius }`, прямоугольник `{ kind: "rect", width, height }` и треугольник `{ kind: "triangle", base, height }`. Напишите `area(shape)` — площадь, округлённую до двух знаков (`Math.round(x * 100) / 100`); `describe(shape)` — строку `"круг r=2"`, `"прямоугольник 3x4"`, `"треугольник 6/2"`; `assertNever(value)` — бросает `Error` с текстом `"Неизвестная фигура: <JSON значения>"`. В `switch` по `kind` в ветке `default` вызывайте `assertNever`, чтобы неизвестный `kind` (данные извне) приводил к ошибке, а не к `undefined`.
starter: |
  type Shape =
    | { kind: "circle"; radius: number }
    | { kind: "rect"; width: number; height: number }
    | { kind: "triangle"; base: number; height: number };

  function assertNever(value: never): never {
  }

  function area(shape: Shape): number {
  }

  function describe(shape: Shape): string {
  }
tests: |
  const shapes: Shape[] = [
    { kind: "circle", radius: 2 },
    { kind: "rect", width: 3, height: 4 },
    { kind: "triangle", base: 6, height: 2 },
  ];
  assert.equal(shapes.map(area), [12.57, 12, 6]);
  assert.equal(shapes.map(describe), ["круг r=2", "прямоугольник 3x4", "треугольник 6/2"]);
  const strange = JSON.parse('{"kind":"hexagon","side":1}') as Shape;
  assert.throws(() => area(strange), 'Неизвестная фигура: {"kind":"hexagon","side":1}');
  assert.throws(() => describe(strange), Error);
solution: |
  type Shape =
    | { kind: "circle"; radius: number }
    | { kind: "rect"; width: number; height: number }
    | { kind: "triangle"; base: number; height: number };

  function assertNever(value: never): never {
    throw new Error("Неизвестная фигура: " + JSON.stringify(value));
  }

  function area(shape: Shape): number {
    let value: number;
    switch (shape.kind) {
      case "circle":
        value = Math.PI * shape.radius ** 2;
        break;
      case "rect":
        value = shape.width * shape.height;
        break;
      case "triangle":
        value = (shape.base * shape.height) / 2;
        break;
      default:
        return assertNever(shape);
    }
    return Math.round(value * 100) / 100;
  }

  function describe(shape: Shape): string {
    switch (shape.kind) {
      case "circle":
        return `круг r=${shape.radius}`;
      case "rect":
        return `прямоугольник ${shape.width}x${shape.height}`;
      case "triangle":
        return `треугольник ${shape.base}/${shape.height}`;
      default:
        return assertNever(shape);
    }
  }
explain: |
  В каждой ветке `switch` компилятор знает точный вариант, поэтому `shape.radius` доступен только у круга. В `default` тип `shape` — `never`: если в `Shape` добавят новую фигуру и забудут ветку, `assertNever(shape)` перестанет компилироваться. А во время работы та же функция защищает от данных, которые не совпали с типом: `as Shape` ничего не проверял.
variants:
  - prompt: |
      Напишите разбор пользовательского ввода с результатом-объединением `Result<T>`: `{ ok: true, value: T }` или `{ ok: false, error: string }`. `parseAge(input: string)` — целое от 0 до 150 (пробелы по краям допустимы): иначе ошибка `"Не число"` (пустая строка или не целое число) или `"Вне диапазона"`. `parseEmail(input: string)` — строка в нижнем регистре без пробелов по краям, ровно одна `@`, перед ней хотя бы символ, после неё точка не первым и не последним символом; иначе `"Неверный адрес"`. `unwrapOr(result, fallback)` — значение или запасное.
    starter: |
      type Result<T> = { ok: true; value: T } | { ok: false; error: string };

      function parseAge(input: string): Result<number> {
      }

      function parseEmail(input: string): Result<string> {
      }

      function unwrapOr<T>(result: Result<T>, fallback: T): T {
      }
    tests: |
      assert.equal(parseAge(" 42 "), { ok: true, value: 42 });
      assert.equal(parseAge("abc"), { ok: false, error: "Не число" });
      assert.equal(parseAge("4.5"), { ok: false, error: "Не число" });
      assert.equal(parseAge(""), { ok: false, error: "Не число" });
      assert.equal(parseAge("200"), { ok: false, error: "Вне диапазона" });
      assert.equal(parseAge("-1"), { ok: false, error: "Вне диапазона" });
      assert.equal(parseEmail(" Anna@Mail.RU "), { ok: true, value: "anna@mail.ru" });
      for (const bad of ["anna", "@mail.ru", "anna@mail", "anna@.ru", "anna@mail.", "a@b@c.ru"]) {
        assert.equal(parseEmail(bad), { ok: false, error: "Неверный адрес" });
      }
      assert.equal(unwrapOr(parseAge("x"), 18), 18);
      assert.equal(unwrapOr(parseAge("30"), 18), 30);
    solution: |
      type Result<T> = { ok: true; value: T } | { ok: false; error: string };

      function parseAge(input: string): Result<number> {
        const text = input.trim();
        const value = Number(text);
        if (text === "" || !Number.isInteger(value)) return { ok: false, error: "Не число" };
        if (value < 0 || value > 150) return { ok: false, error: "Вне диапазона" };
        return { ok: true, value };
      }

      function parseEmail(input: string): Result<string> {
        const email = input.trim().toLowerCase();
        const parts = email.split("@");
        const domain = parts[1] ?? "";
        const dot = domain.indexOf(".");
        const valid = parts.length === 2 && parts[0].length > 0
          && dot > 0 && !domain.endsWith(".");
        return valid ? { ok: true, value: email } : { ok: false, error: "Неверный адрес" };
      }

      function unwrapOr<T>(result: Result<T>, fallback: T): T {
        return result.ok ? result.value : fallback;
      }
    explain: |
      Результат-объединение — альтернатива исключениям для ожидаемых ошибок ввода: вызывающий код обязан проверить `ok`, прежде чем взять `value`, — компилятор не даст забыть. `ok` — метка размеченного объединения, как `kind` у фигур. `Number("")` равно 0, поэтому пустую строку проверяют отдельно.
```

```quiz
id: guard-task
type: code
lang: typescript
prompt: |
  Ответ сервера приходит строкой JSON, и доверять ему нельзя. Напишите предикат `isUser(value: unknown): value is User` — объект (не `null` и не массив) с `id` — целым положительным числом, `name` — непустой строкой, `email` — строкой или отсутствует, `roles` — массивом строк. И `parseUsers(json: string)` — возвращает `{ users, invalid }`: `users` — подходящие элементы массива, `invalid` — сколько элементов отброшено. Если JSON не разбирается или это не массив — `{ users: [], invalid: -1 }`.
starter: |
  interface User {
    id: number;
    name: string;
    email?: string;
    roles: string[];
  }

  function isUser(value: unknown): value is User {
  }

  function parseUsers(json: string): { users: User[]; invalid: number } {
  }
tests: |
  assert.ok(isUser({ id: 1, name: "Аня", roles: ["admin"] }));
  assert.ok(isUser({ id: 2, name: "Боб", email: "b@b.ru", roles: [] }));
  assert.notOk(isUser(null));
  assert.notOk(isUser([1, "Аня", []]));
  assert.notOk(isUser({ id: "1", name: "Аня", roles: [] }));
  assert.notOk(isUser({ id: 1.5, name: "Аня", roles: [] }));
  assert.notOk(isUser({ id: 0, name: "Аня", roles: [] }));
  assert.notOk(isUser({ id: 1, name: "", roles: [] }));
  assert.notOk(isUser({ id: 1, name: "Аня", email: 5, roles: [] }));
  assert.notOk(isUser({ id: 1, name: "Аня", roles: ["admin", 7] }));
  assert.notOk(isUser({ id: 1, name: "Аня" }));

  const json = '[{"id":1,"name":"Аня","roles":["admin"]},{"id":"2","name":"Боб","roles":[]},{"id":3,"name":"Вера","roles":[]}]';
  const result = parseUsers(json);
  assert.equal(result.users.map(u => u.name), ["Аня", "Вера"]);
  assert.equal(result.invalid, 1);
  assert.equal(parseUsers("{oops"), { users: [], invalid: -1 });
  assert.equal(parseUsers('{"id":1}'), { users: [], invalid: -1 });
solution: |
  interface User {
    id: number;
    name: string;
    email?: string;
    roles: string[];
  }

  function isUser(value: unknown): value is User {
    if (typeof value !== "object" || value === null || Array.isArray(value)) return false;
    const v = value as Record<string, unknown>;
    return typeof v.id === "number" && Number.isInteger(v.id) && v.id > 0
      && typeof v.name === "string" && v.name.length > 0
      && (v.email === undefined || typeof v.email === "string")
      && Array.isArray(v.roles) && v.roles.every(role => typeof role === "string");
  }

  function parseUsers(json: string): { users: User[]; invalid: number } {
    let data: unknown;
    try {
      data = JSON.parse(json);
    } catch {
      return { users: [], invalid: -1 };
    }
    if (!Array.isArray(data)) return { users: [], invalid: -1 };
    const users = data.filter(isUser);
    return { users, invalid: data.length - users.length };
  }
explain: |
  Типы не существуют во время работы, поэтому данные извне проверяют руками: `JSON.parse` возвращает `unknown`, а предикат превращает его в `User` только после всех проверок. `data.filter(isUser)` благодаря предикату возвращает `User[]`, а не `unknown[]`. В реальных проектах то же делают библиотеки валидации (например, Zod): схема одновременно проверяет данные и даёт тип.
variants:
  - prompt: |
      События интерфейса — размеченное объединение `UiEvent`: `{ type: "click", x, y }`, `{ type: "key", key, ctrl }`, `{ type: "scroll", delta }`. Напишите `isUiEvent(value: unknown): value is UiEvent` (проверяет метку и типы полей: числа, строка `key`, логическое `ctrl`), и `summarize(events: unknown[])` — объект `{ clicks, keys, scroll, invalid }`: число кликов, строка нажатых клавиш (с `ctrl` — как `"^c"`, иначе сама клавиша), сумма прокрутки и число неподходящих элементов.
    starter: |
      type UiEvent =
        | { type: "click"; x: number; y: number }
        | { type: "key"; key: string; ctrl: boolean }
        | { type: "scroll"; delta: number };

      function isUiEvent(value: unknown): value is UiEvent {
      }

      function summarize(events: unknown[]): { clicks: number; keys: string; scroll: number; invalid: number } {
      }
    tests: |
      const events: unknown[] = [
        { type: "click", x: 1, y: 2 },
        { type: "key", key: "a", ctrl: false },
        { type: "key", key: "c", ctrl: true },
        { type: "scroll", delta: -30 },
        { type: "scroll", delta: 50 },
        { type: "click", x: "1", y: 2 },
        { type: "hover" },
        null,
        "click",
      ];
      assert.ok(isUiEvent(events[0]));
      assert.notOk(isUiEvent(events[5]));
      assert.notOk(isUiEvent({ type: "key", key: "a" }));
      assert.equal(summarize(events), { clicks: 1, keys: "a^c", scroll: 20, invalid: 4 });
    solution: |
      type UiEvent =
        | { type: "click"; x: number; y: number }
        | { type: "key"; key: string; ctrl: boolean }
        | { type: "scroll"; delta: number };

      function isUiEvent(value: unknown): value is UiEvent {
        if (typeof value !== "object" || value === null) return false;
        const v = value as Record<string, unknown>;
        switch (v.type) {
          case "click": return typeof v.x === "number" && typeof v.y === "number";
          case "key": return typeof v.key === "string" && typeof v.ctrl === "boolean";
          case "scroll": return typeof v.delta === "number";
          default: return false;
        }
      }

      function summarize(events: unknown[]): { clicks: number; keys: string; scroll: number; invalid: number } {
        const summary = { clicks: 0, keys: "", scroll: 0, invalid: 0 };
        for (const event of events) {
          if (!isUiEvent(event)) {
            summary.invalid++;
            continue;
          }
          switch (event.type) {
            case "click": summary.clicks++; break;
            case "key": summary.keys += (event.ctrl ? "^" : "") + event.key; break;
            case "scroll": summary.scroll += event.delta; break;
          }
        }
        return summary;
      }
    explain: |
      После `isUiEvent(event)` тип сужается до `UiEvent`, а `switch` по метке — до конкретного варианта, поэтому `event.delta` доступен только в ветке прокрутки. Проверка метки и полей в одном месте позволяет остальному коду доверять типам.
```

::::

::::traps

- **Типы стираются**: во время работы их нет, `as` ничего не проверяет и не преобразует.
- **Данные извне — `unknown`**, проверять перед использованием.
- **`any` прячет ошибки** до запуска.
- **Совместимость структурная**, но литерал с лишним свойством — ошибка.
- **У объединения доступно только общее** — сначала сузить.
- **`!` убирает `null` без проверки.**
- **`enum` существует во время работы**, остальные типы — нет.
- **Задачи на сайте проверяют поведение**, а не типы.

::::

::::summary

```quiz
id: ts-basics-recall
type: recall
prompt: Что нужно знать о типах в TypeScript?
answer: |
  **Основа:** JavaScript с типами; tsc проверяет и стирает типы; ошибки до запуска; во время работы типов нет, данные извне проверять самим; strict и strictNullChecks (null явно: string | null).
  **Типы:** вывод типов, аннотации на границах; string, number, boolean, bigint, null, undefined, массивы, кортежи, литеральные типы; any (без проверок) vs unknown (сначала сузить); void, never.
  **Объекты:** interface и type (type — для объединений, кортежей; interface дополняется и расширяется); необязательные и readonly свойства; структурная типизация и проверка лишних свойств у литералов; объединения | и пересечения &; enum (существует во время работы, обратное отображение у числового) или объединение литералов.
  **Сужение:** typeof, instanceof, in, сравнение с null и литералами; размеченные объединения с меткой; проверка полноты через never; предикаты value is T; ?. и ! (без проверки).
  **Middle:** as const и typeof arr[number], satisfies.
```

::::

::::test

```quiz
id: test-erased
type: choice
part: "Зачем типы и базовые типы"
prompt: Что происходит с типами TypeScript при компиляции в JavaScript?
options:
  - "Удаляются: в работающем коде их нет (кроме enum, который становится объектом)"
  - "Превращаются в проверки во время работы"
  - "Сохраняются в комментариях и проверяются браузером"
  - "Браузер выполняет TypeScript напрямую"
answer: 0
explain: |
  Поэтому TypeScript защищает от ошибок в коде, но не от неверных данных с сервера.
```

```quiz
id: test-inference
type: choice
part: "Зачем типы и базовые типы"
prompt: "Какой тип выведет компилятор для const status = \"new\" и для let status2 = \"new\"?"
options:
  - "\"new\" (литеральный тип) и string"
  - "string и string"
  - "\"new\" и \"new\""
  - "any и string"
answer: 0
explain: |
  `const` не меняется, поэтому тип сужен до литерала. `let` можно переприсвоить любой строкой.
```

```quiz
id: test-tuple
type: choice
part: "Зачем типы и базовые типы"
prompt: "Чем тип [string, number] отличается от (string | number)[]?"
options:
  - "Кортеж: ровно два элемента, первый — строка, второй — число; массив — любое число элементов любого из двух типов"
  - "Ничем"
  - "Кортеж нельзя изменять"
  - "Массив хранит только строки"
answer: 0
explain: |
  Кортежи удобны для пар вроде `[value, setValue]` — так возвращает результат `useState` в React.
```

```quiz
id: test-never
type: choice
part: "Зачем типы и базовые типы"
prompt: "Какой возвращаемый тип точнее всего описывает функцию function fail(message: string) { throw new Error(message); }?"
options:
  - "never: функция никогда не возвращает управление"
  - "void"
  - "undefined"
  - "Error"
answer: 0
explain: |
  `void` — функция завершается, но ничего не возвращает; `never` — не завершается нормально вовсе. Без аннотации компилятор выведет для такой функции `void`, поэтому `never` пишут явно, как у `assertNever`.
```

```quiz
id: test-optional
type: choice
part: "Объекты, интерфейсы и объединения"
prompt: "Какой тип у свойства user.email, если в интерфейсе написано email?: string?"
options:
  - "string | undefined"
  - "string"
  - "string | null"
  - "any"
answer: 0
explain: |
  Необязательное свойство может отсутствовать — тогда при чтении получится `undefined`.
```

```quiz
id: test-readonly
type: choice
part: "Объекты, интерфейсы и объединения"
prompt: "Свойство объявлено как readonly createdAt: Date. Что из этого скомпилируется?"
options:
  - "user.createdAt.setFullYear(2020): readonly запрещает присваивание свойства, но не изменение объекта внутри"
  - "user.createdAt = new Date()"
  - "delete user.createdAt"
  - "Ни то, ни другое"
answer: 0
explain: |
  `readonly`, как и `const`, защищает ссылку, а не содержимое объекта.
```

```quiz
id: test-intersection
type: choice
part: "Объекты, интерфейсы и объединения"
prompt: "Какие свойства есть у значения типа { id: number } & { name: string }?"
options:
  - "И id, и name"
  - "Только id или только name"
  - "Ни одного"
  - "Только общие свойства"
answer: 0
explain: |
  Пересечение требует всего из обоих типов, объединение — одного из них.
```

```quiz
id: test-string-enum
type: output
lang: typescript
part: "Объекты, интерфейсы и объединения"
prompt: Что выведет код?
code: |
  enum Role { Admin = "admin", User = "user" }
  const role: Role = Role.Admin;
  console.log(role, Object.keys(Role).join(","));
answer: "admin Admin,User"
explain: |
  Строковый enum компилируется в объект `{ Admin: "admin", User: "user" }`; обратного отображения у него нет.
```

```quiz
id: test-typeof-narrow
type: choice
part: "Сужение типов"
prompt: "Какой тип у value внутри if (value instanceof Date) { ... }, если value: string | Date?"
options:
  - "Date"
  - "string | Date"
  - "string"
  - "unknown"
answer: 0
explain: |
  `instanceof` сужает тип до класса, а в ветке `else` останется `string`.
```

```quiz
id: test-optional-chain
type: output
lang: typescript
part: "Сужение типов"
prompt: Что выведет код?
code: |
  type Order = { customer?: { address?: { city: string } } };
  const order: Order = { customer: {} };
  console.log(order.customer?.address?.city ?? "нет адреса");
answer: "нет адреса"
explain: |
  Опциональная цепочка останавливается на первом `undefined` и возвращает `undefined`, а `??` подставляет запасное значение.
```

```quiz
id: test-predicate
type: choice
part: "Сужение типов"
prompt: "Что означает возвращаемый тип value is User у функции isUser(value: unknown)?"
options:
  - "Если функция вернула true, компилятор будет считать value типом User в этой ветке"
  - "Функция возвращает User"
  - "Функция бросает исключение, если value не User"
  - "Функция преобразует value в User"
answer: 0
explain: |
  Это предикат типа. Компилятор не проверяет его тело — за правильность проверки отвечает автор.
```

```quiz
id: test-exhaustive
type: choice
part: "Сужение типов"
prompt: "Зачем в default у switch по размеченному объединению писать assertNever(shape)?"
options:
  - "Если в объединение добавят вариант и забудут ветку, код перестанет компилироваться; во время работы неизвестный вариант бросит исключение"
  - "Чтобы switch работал быстрее"
  - "Это обязательно по синтаксису"
  - "Чтобы TypeScript создал недостающую ветку"
answer: 0
explain: |
  Когда все варианты разобраны, в `default` у значения тип `never`, и только тогда вызов `assertNever` компилируется.
```

```quiz
id: test-as-const
type: choice
part: "Сужение типов"
level: middle
prompt: "Что делает as const в const point = { x: 1, y: 2 } as const?"
options:
  - "Типы свойств становятся литералами 1 и 2, а сами свойства — readonly"
  - "Замораживает объект во время работы, как Object.freeze"
  - "Превращает объект в константу enum"
  - "Ничего"
answer: 0
explain: |
  `as const` действует только на типы; во время работы объект можно изменить, если обойти компилятор.
```

```quiz
id: test-satisfies
type: choice
part: "Сужение типов"
level: middle
prompt: "Чем const theme = { primary: \"#333\" } satisfies Record<string, string> лучше аннотации const theme: Record<string, string> = ...?"
options:
  - "satisfies проверяет соответствие типу, но сохраняет выведенный тип: компилятор знает, что есть именно primary"
  - "satisfies преобразует значения в строки"
  - "Аннотация не проверяет тип"
  - "Ничем"
answer: 0
explain: |
  С аннотацией `Record<string, string>` любое `theme.whatever` считалось бы строкой, а опечатка в ключе не нашлась бы.
```

::::
