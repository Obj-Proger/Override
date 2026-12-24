---
id: fe.js.basics
title: JavaScript, типы и приведение
level: junior
tracks: [frontend, fullstack]
minutes: 45
order: 1
requires: [fe.htmlcss.css]
quickCheck: [typeof-null, strict-equality, let-const-var, falsy-values]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-plus
type: output
lang: javascript
prompt: Что выведет код?
code: |
  console.log("5" + 3, "5" - 3);
answer: "53 2"
explain: |
  `+` со строкой склеивает строки, а `-` бывает только числовым, поэтому строка `"5"` превращается в число. Неявные преобразования — главная особенность JavaScript, которую нужно знать.
```

::::

::::part Значения и типы

### JavaScript с точки зрения C#-разработчика

JavaScript — язык с **динамической типизацией**: тип есть у значения, а не у переменной. Одна переменная может хранить сначала число, потом строку. Код выполняется в браузере и в Node.js; движок компилирует его на лету (JIT).

### Восемь типов

**Примитивы** — неизменяемые значения, копируются целиком:

| Тип | Пример |
|---|---|
| `number` | `42`, `3.14`, `NaN`, `Infinity` — одно число двойной точности на всё |
| `bigint` | `9007199254740993n` — целые произвольной длины |
| `string` | `"текст"`, `'текст'`, `` `шаблон ${x}` `` |
| `boolean` | `true`, `false` |
| `undefined` | значение «не задано»: у объявленной, но не присвоенной переменной |
| `null` | «намеренно пусто» |
| `symbol` | уникальный идентификатор |

И **объекты** (`object`) — всё остальное: обычные объекты, массивы, функции, даты, `Map`. Объекты передаются **по ссылке**, как классы в C#.

### typeof

```javascript
typeof 42            // "number"
typeof "a"           // "string"
typeof undefined     // "undefined"
typeof {}            // "object"
typeof []            // "object" — массив тоже объект
typeof null          // "object" — историческая ошибка языка
typeof function(){}  // "function"
```

Массив проверяют `Array.isArray(x)`, `null` — сравнением `x === null`.

### number

Все числа — 64-битные с плавающей точкой (как `double`). Отсюда:

- `0.1 + 0.2` даёт `0.30000000000000004` — деньги считают в копейках целыми числами;
- целые точны только до `Number.MAX_SAFE_INTEGER` (2⁵³ − 1); id больше — строкой или `bigint`;
- деление на ноль даёт `Infinity`, а не исключение;
- `NaN` (not a number) — результат неудачной операции: `"abc" * 2`. **`NaN` не равен ничему, даже себе**: проверка `Number.isNaN(x)`.

### Строки

Строки неизменяемы, как в C#. Шаблонные строки в обратных кавычках подставляют выражения и могут быть многострочными: `` `Итого: ${price * count} ₽` ``. Длина `length` считается в UTF-16 кодовых единицах: у эмодзи она 2.

```quiz
id: typeof-null
type: output
lang: javascript
prompt: Что выведет код?
code: |
  console.log(typeof null, typeof []);
answer: "object object"
explain: |
  `typeof null === "object"` — ошибка первой версии языка, которую оставили ради совместимости. Массив — объект; проверяют его `Array.isArray`.
variants:
  - code: |
      console.log(typeof undefined, typeof NaN);
    answer: "undefined number"
    explain: |
      `NaN` — особое значение типа `number`: «результат числовой операции, который не является числом».
  - code: |
      console.log(typeof function () {}, typeof Symbol());
    answer: "function symbol"
    explain: |
      Функции — объекты, но `typeof` для них возвращает `"function"`: так их удобно отличать.
```

```quiz
id: nan-self
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const x = Number("abc");
  console.log(x === x, Number.isNaN(x));
answer: "false true"
explain: |
  `NaN` не равен ничему, даже самому себе. Поэтому `x === NaN` всегда `false`, а проверяют `Number.isNaN`.
```

```quiz
id: float-sum
type: output
lang: javascript
prompt: Что выведет код?
code: |
  console.log(0.1 + 0.2 === 0.3);
answer: "false"
explain: |
  0.1 и 0.2 не представимы точно в двоичной дроби, сумма получается 0.30000000000000004. Деньги хранят в целых копейках.
```

::::

::::part Переменные и область видимости

### let, const и var

| | `let` | `const` | `var` |
|---|---|---|---|
| Область видимости | блок `{ }` | блок `{ }` | вся функция |
| Переприсвоить | можно | нельзя | можно |
| До объявления | ошибка (TDZ) | ошибка (TDZ) | `undefined` |

В современном коде: **`const` по умолчанию**, `let` — если значение будет меняться, `var` — никогда.

`const` запрещает **переприсваивать переменную**, а не менять объект:

```javascript
const cart = [];
cart.push("книга");  // можно: меняется содержимое массива
cart = [];           // TypeError: переменной нельзя присвоить новое значение
```

### Всплытие (hoisting)

Объявления «поднимаются» в начало своей области видимости:

- `var x` поднимается и сразу получает `undefined` — обращение до объявления даёт `undefined`, а не ошибку;
- `let` и `const` тоже известны с начала блока, но до строки объявления находятся во **временной мёртвой зоне** (TDZ): обращение даёт `ReferenceError`;
- **объявление функции** (`function f() {}`) поднимается целиком: её можно вызвать выше по коду. Функциональное выражение (`const f = () => {}`) — нет.

### var и замыкания в цикле

Классическая ловушка: у `var` одна переменная на всю функцию, у `let` — новая на каждой итерации цикла.

```javascript
for (var i = 0; i < 3; i++) setTimeout(() => console.log(i));  // 3 3 3
for (let j = 0; j < 3; j++) setTimeout(() => console.log(j));  // 0 1 2
```

Функции из `setTimeout` выполнятся после цикла и увидят одну общую `i`, которая уже равна 3. С `let` у каждой итерации своя `j`.

### Строгий режим

`"use strict"` в начале файла или функции включает строгий режим: присваивание необъявленной переменной — ошибка, а не создание глобальной. Модули (`import`/`export`) и классы всегда строгие.

```quiz
id: let-const-var
type: output
lang: javascript
prompt: Что выведет код?
code: |
  function f() {
    console.log(a);
    var a = 5;
  }
  f();
answer: "undefined"
explain: |
  Объявление `var a` поднимается в начало функции и получает `undefined`; присваивание `5` остаётся на месте.
variants:
  - code: |
      function f() {
        try {
          console.log(a);
        } catch (e) {
          console.log(e.name);
        }
        let a = 5;
      }
      f();
    answer: "ReferenceError"
    explain: |
      `let` до объявления находится во временной мёртвой зоне: обращение к нему — `ReferenceError`.
  - code: |
      const items = [1];
      items.push(2);
      console.log(items.length);
    answer: "2"
    explain: |
      `const` запрещает переприсваивать переменную, но содержимое массива менять можно.
```

```quiz
id: var-loop
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const fns = [];
  for (var i = 0; i < 3; i++) fns.push(() => i);
  console.log(fns.map(f => f()).join(" "));
answer: "3 3 3"
explain: |
  У `var` одна переменная `i` на всю функцию, и к моменту вызова она равна 3. С `let` вышло бы `0 1 2`: у каждой итерации своя переменная.
variants:
  - code: |
      const fns = [];
      for (let i = 0; i < 3; i++) fns.push(() => i);
      console.log(fns.map(f => f()).join(" "));
    answer: "0 1 2"
    explain: |
      `let` в заголовке цикла создаёт новую переменную на каждой итерации, и каждая функция запоминает свою.
```

```quiz
id: hoist-function
type: choice
prompt: Почему sayHi() работает, если вызвана выше строки function sayHi() { ... }, но падает, если функция записана как const sayHi = () => { ... }?
options:
  - "Объявление function поднимается целиком, а const до строки объявления находится во временной мёртвой зоне"
  - "Стрелочные функции нельзя вызывать"
  - "function работает только в строгом режиме"
  - "Это зависит от браузера"
answer: 0
explain: |
  Функциональное выражение — обычная переменная, значение ей присваивается только на своей строке.
```

::::

::::part Сравнение и приведение

### == и ===

- `===` (строгое равенство) сравнивает **без приведения**: разные типы — сразу `false`.
- `==` (нестрогое) сначала приводит типы по запутанным правилам: `"1" == 1` → `true`, `0 == ""` → `true`, `null == undefined` → `true`, но `null == 0` → `false`.

**Всегда используйте `===` и `!==`**. Единственное распространённое исключение — `x == null`, которое ловит и `null`, и `undefined`.

Объекты сравниваются **по ссылке**: `[1] === [1]` и `{} === {}` дают `false` — это разные объекты.

### Ложные значения

В условии любое значение приводится к `boolean`. **Ложных** (falsy) значений ровно восемь: `false`, `0`, `-0`, `0n`, `""`, `null`, `undefined`, `NaN`. Всё остальное истинно, включая `"0"`, `"false"`, `[]` и `{}`.

```javascript
if (items.length) { }  // ок: 0 — ложно
if (name) { }          // пустая строка — ложно
```

### Неявные преобразования

- `+` с хотя бы одной строкой склеивает: `"5" + 3` → `"53"`, `1 + 2 + "3"` → `"33"` (слева направо).
- Остальные арифметические операторы приводят к числу: `"5" - 3` → `2`, `"5" * "2"` → `10`.
- `Number("")` → `0`, `Number(" 42 ")` → `42`, `Number("42px")` → `NaN`, `parseInt("42px")` → `42`.

Явное преобразование понятнее: `Number(x)`, `String(x)`, `Boolean(x)`.

### Операторы ?? и ?.

- `a || b` — `b`, если `a` **ложно**: `0 || 10` → `10` (ноль потерян!).
- `a ?? b` — `b`, только если `a` равно `null` или `undefined`: `0 ?? 10` → `0`. Для значений по умолчанию правильнее `??`.
- `user?.address?.city` — `undefined`, если что-то по пути `null`/`undefined`, вместо ошибки. Как `?.` в C#.

:::level middle

### Как работает ==

Упрощённо: `null` и `undefined` равны только друг другу; если один операнд число, а другой строка — строка приводится к числу; `boolean` сначала превращается в число (`true` → 1); объект приводится к примитиву через `valueOf`/`toString` (`[]` → `""`, `[1,2]` → `"1,2"`). Отсюда `[] == false` → `true`: `false` → 0, `[]` → `""` → 0.

`Object.is(a, b)` — как `===`, но `Object.is(NaN, NaN)` → `true`, а `Object.is(0, -0)` → `false`.

```quiz
id: loose-array
type: output
lang: javascript
prompt: Что выведет код?
code: |
  console.log([] == false, [1, 2] == "1,2");
answer: "true true"
explain: |
  Массив приводится к строке: `[]` → `""`, `[1, 2]` → `"1,2"`. `false` → 0, `""` → 0, поэтому первое тоже `true`.
```

:::

```quiz
id: strict-equality
type: output
lang: javascript
prompt: Что выведет код?
code: |
  console.log("1" == 1, "1" === 1);
answer: "true false"
explain: |
  `==` приводит строку к числу, `===` сравнивает без приведения: типы разные — `false`.
variants:
  - code: |
      console.log(null == undefined, null === undefined);
    answer: "true false"
    explain: |
      `null` и `undefined` нестрого равны только друг другу. Поэтому `x == null` ловит оба.
  - code: |
      console.log([1] === [1], {} == {});
    answer: "false false"
    explain: |
      Объекты сравниваются по ссылке: это два разных массива и два разных объекта.
```

```quiz
id: falsy-values
type: multi
prompt: Какие значения ложны в условии if?
options:
  - "0"
  - "\"\" (пустая строка)"
  - "\"0\" (строка с нулём)"
  - "[] (пустой массив)"
  - "null"
  - "NaN"
answer: [0, 1, 4, 5]
explain: |
  Ложных значений восемь: `false`, `0`, `-0`, `0n`, `""`, `null`, `undefined`, `NaN`. Непустая строка `"0"` и пустой массив истинны.
variants:
  - options:
      - "undefined"
      - "\"false\""
      - "{} (пустой объект)"
      - "-0"
      - "\" \" (строка из пробела)"
      - "0n"
    answer: [0, 3, 5]
    explain: |
      Строка из пробела непустая, а любой объект истинен, даже пустой.
```

```quiz
id: nullish
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const count = 0;
  console.log(count || 10, count ?? 10);
answer: "10 0"
explain: |
  `||` подставляет значение по умолчанию для любого ложного, включая 0. `??` — только для `null` и `undefined`.
variants:
  - code: |
      const user = { profile: null };
      console.log(user.profile?.name ?? "аноним");
    answer: "аноним"
    explain: |
      `?.` возвращает `undefined` вместо ошибки, а `??` подставляет значение по умолчанию.
```

```quiz
id: concat-order
type: output
lang: javascript
prompt: Что выведет код?
code: |
  console.log(1 + 2 + "3", "1" + 2 + 3);
answer: "33 123"
explain: |
  `+` вычисляется слева направо. В первом случае сначала 1 + 2 = 3, потом склейка с `"3"`. Во втором строка появляется сразу, и дальше всё склеивается.
```

::::

::::practice

```quiz
id: type-of-task
type: code
lang: javascript
prompt: |
  Напишите `typeName(value)` — точный тип значения: `"null"`, `"undefined"`, `"nan"` (для `NaN`), `"number"`, `"bigint"`, `"string"`, `"boolean"`, `"symbol"`, `"function"`, `"array"`, `"date"`, `"map"`, `"set"`, `"regexp"`, и `"object"` для остального. И `isEmpty(value)` — `true` для `null`, `undefined`, пустой строки и строки из одних пробелов, пустого массива, пустых `Map` и `Set` и объекта без собственных ключей; для чисел, `false`, функций и дат — `false`.
starter: |
  function typeName(value) {
  }

  function isEmpty(value) {
  }
tests: |
  assert.equal([null, undefined, NaN, 1, 2n, "", true, Symbol(), () => 1].map(typeName),
    ["null", "undefined", "nan", "number", "bigint", "string", "boolean", "symbol", "function"]);
  assert.equal([[], new Date(0), new Map(), new Set(), /a/, {}, Object.create(null)].map(typeName),
    ["array", "date", "map", "set", "regexp", "object", "object"]);
  assert.equal([null, undefined, "", "  ", [], new Map(), new Set(), {}].map(isEmpty), [true, true, true, true, true, true, true, true]);
  assert.equal([0, false, "0", [0], { a: undefined }, new Set([1]), () => {}, new Date(0)].map(isEmpty), [false, false, false, false, false, false, false, false]);
solution: |
  function typeName(value) {
    if (value === null) return "null";
    if (Number.isNaN(value)) return "nan";
    if (typeof value !== "object") return typeof value;
    if (Array.isArray(value)) return "array";
    if (value instanceof Date) return "date";
    if (value instanceof Map) return "map";
    if (value instanceof Set) return "set";
    if (value instanceof RegExp) return "regexp";
    return "object";
  }

  function isEmpty(value) {
    switch (typeName(value)) {
      case "null":
      case "undefined":
        return true;
      case "string":
        return value.trim() === "";
      case "array":
        return value.length === 0;
      case "map":
      case "set":
        return value.size === 0;
      case "object":
        return Object.keys(value).length === 0;
      default:
        return false;
    }
  }
explain: |
  `typeof` не отличает `null`, массивы, даты и обычные объекты — для них нужны `=== null`, `Array.isArray` и `instanceof`. `Number.isNaN` проверяется до `typeof`: `typeof NaN` — `"number"`. Объект `{ a: undefined }` не пуст: ключ есть, хоть и без значения.
variants:
  - prompt: |
      Напишите `toNumber(input)` — строгий разбор числа из поля ввода. Пробелы по краям отбрасываются; пробелы внутри и `_` между цифрами разрешены как разделители разрядов (`"1 000"`, `"1_000"`); запятая или точка — десятичный разделитель (одна). Всё остальное (`"12px"`, `""`, `"1.2.3"`, `"abc"`, `"Infinity"`) — `null`, в отличие от `Number`, который превращает `""` в 0, и `parseFloat`, который читает `"12px"` как 12. Знак минус в начале допустим.
    starter: |
      function toNumber(input) {
      }
    tests: |
      assert.equal(toNumber(" 42 "), 42);
      assert.equal(toNumber("-3,5"), -3.5);
      assert.equal(toNumber("1 000 000.25"), 1000000.25);
      assert.equal(toNumber("1_000"), 1000);
      assert.equal(toNumber(""), null);
      assert.equal(toNumber("   "), null);
      assert.equal(toNumber("12px"), null);
      assert.equal(toNumber("1.2.3"), null);
      assert.equal(toNumber("Infinity"), null);
      assert.equal(toNumber("0x10"), null);
      assert.equal(toNumber("-"), null);
    solution: |
      function toNumber(input) {
        const text = String(input).trim().replace(/(\d)[ _](?=\d)/g, "$1").replace(",", ".");
        if (!/^-?\d+(\.\d+)?$/.test(text)) return null;
        return Number(text);
      }
    explain: |
      `Number("")` возвращает 0, а `parseFloat("12px")` — 12: для проверки ввода оба слишком снисходительны, и ошибка пользователя тихо превратится в число. Регулярное выражение описывает ровно допустимый формат, а `Number` вызывается только для проверенной строки.
```

```quiz
id: money-task
type: code
lang: javascript
prompt: |
  Числа с плавающей точкой теряют копейки, поэтому деньги считают в целых копейках. Напишите `toCents(text)` — `"12.5"` → `1250`, `"0.1"` → `10`, `"3"` → `300`, `"-1.05"` → `-105`; больше двух знаков после точки — `RangeError`. `formatRub(cents)` — строка с пробелами между разрядами и двумя знаками после запятой: `123456789` → `"1 234 567,89"`, `-5` → `"-0,05"`. И `splitBill(totalCents, people)` — разделить счёт поровну так, чтобы сумма частей совпала с итогом: лишние копейки получают первые участники (`splitBill(1000, 3)` → `[334, 333, 333]`).
starter: |
  function toCents(text) {
  }

  function formatRub(cents) {
  }

  function splitBill(totalCents, people) {
  }
tests: |
  assert.equal(["12.5", "0.1", "3", "-1.05", "0.29"].map(toCents), [1250, 10, 300, -105, 29]);
  assert.throws(() => toCents("1.005"), RangeError);
  assert.equal(formatRub(123456789), "1 234 567,89");
  assert.equal(formatRub(-5), "-0,05");
  assert.equal(formatRub(100000), "1 000,00");
  assert.equal(splitBill(1000, 3), [334, 333, 333]);
  assert.equal(splitBill(10, 4), [3, 3, 2, 2]);
  assert.equal(splitBill(1000, 3).reduce((a, b) => a + b, 0), 1000);
solution: |
  function toCents(text) {
    const negative = text.startsWith("-");
    const [whole, fraction = ""] = text.replace("-", "").split(".");
    if (fraction.length > 2) throw new RangeError("Больше двух знаков после точки");
    const cents = Number(whole) * 100 + Number(fraction.padEnd(2, "0"));
    return negative ? -cents : cents;
  }

  function formatRub(cents) {
    const sign = cents < 0 ? "-" : "";
    const abs = Math.abs(cents);
    const rubles = String(Math.floor(abs / 100)).replace(/\B(?=(\d{3})+(?!\d))/g, " ");
    const kopecks = String(abs % 100).padStart(2, "0");
    return `${sign}${rubles},${kopecks}`;
  }

  function splitBill(totalCents, people) {
    const base = Math.floor(totalCents / people);
    const extra = totalCents - base * people;
    return Array.from({ length: people }, (_, i) => base + (i < extra ? 1 : 0));
  }
explain: |
  `Math.round(0.29 * 100)` даёт 29, но `0.29 * 100` — это 28.999999999999996: умножение дробных чисел ненадёжно, поэтому строка разбирается на целую и дробную части. При делении счёта копейка, которая не делится, должна достаться кому-то, иначе сумма частей разойдётся с итогом. В браузере для вывода есть `Intl.NumberFormat`, но разделитель там — неразрывный пробел.
variants:
  - prompt: |
      Напишите `addPrices(prices)` — сумма цен-строк вида `"19.99"` без ошибок плавающей точки (через целые копейки), результат — строка с двумя знаками: `["0.1", "0.2"]` → `"0.30"`. И `applyDiscount(price, percent)` — цена-строка после скидки в процентах (целое число от 0 до 100), копейки округляются вниз в пользу магазина: `("999.99", 15)` → `"849.99"`. Процент вне диапазона — `RangeError`.
    starter: |
      function addPrices(prices) {
      }

      function applyDiscount(price, percent) {
      }
    tests: |
      assert.equal(addPrices(["0.1", "0.2"]), "0.30");
      assert.equal(addPrices(["19.99", "5", "0.01"]), "25.00");
      assert.equal(addPrices([]), "0.00");
      assert.equal(applyDiscount("999.99", 15), "849.99");
      assert.equal(applyDiscount("100", 0), "100.00");
      assert.equal(applyDiscount("0.99", 50), "0.49");
      assert.throws(() => applyDiscount("10", 120), RangeError);
    solution: |
      function cents(price) {
        const [whole, fraction = ""] = price.split(".");
        return Number(whole) * 100 + Number(fraction.padEnd(2, "0"));
      }

      function format(total) {
        return `${Math.floor(total / 100)}.${String(total % 100).padStart(2, "0")}`;
      }

      function addPrices(prices) {
        return format(prices.reduce((sum, price) => sum + cents(price), 0));
      }

      function applyDiscount(price, percent) {
        if (!Number.isInteger(percent) || percent < 0 || percent > 100) throw new RangeError("Процент от 0 до 100");
        return format(Math.floor(cents(price) * (100 - percent) / 100));
      }
    explain: |
      `0.1 + 0.2` в числах с плавающей точкой — `0.30000000000000004`, а `10 + 20` копеек — ровно 30. Целые числа точны до 2⁵³, этого хватает для любых цен. Правило округления (вниз, вверх, банковское) — решение бизнеса; его пишут явно, а не оставляют на волю `toFixed`.
```

::::

::::traps

- **`typeof null` — `"object"`**, массив тоже `"object"`.
- **`NaN !== NaN`** — проверка `Number.isNaN`.
- **`0.1 + 0.2 !== 0.3`** — деньги в целых копейках.
- **`==` приводит типы** — всегда `===`.
- **Объекты сравниваются по ссылке.**
- **`"0"`, `[]`, `{}` истинны.**
- **`||` теряет 0 и `""`** — для значений по умолчанию `??`.
- **`const` не делает объект неизменяемым.**
- **`var` — одна переменная на функцию**: ловушка с замыканиями в цикле.

::::

::::summary

```quiz
id: js-basics-recall
type: recall
prompt: Что нужно знать о типах и переменных в JavaScript?
answer: |
  **Типы:** динамическая типизация; примитивы number, bigint, string, boolean, undefined, null, symbol (неизменяемые, по значению) и объекты (по ссылке); typeof и его странности (null и массив — "object"), Array.isArray.
  **number:** double: 0.1 + 0.2, MAX_SAFE_INTEGER, Infinity вместо исключения, NaN не равен себе — Number.isNaN.
  **Переменные:** const по умолчанию, let, не var; блочная область видимости; const не замораживает объект; всплытие: var → undefined, let/const → TDZ (ReferenceError), объявление функции поднимается целиком; var в цикле с замыканиями.
  **Сравнение:** === всегда; == приводит типы, кроме x == null; объекты — по ссылке; 8 ложных значений, "0" и [] истинны.
  **Приведение:** + со строкой склеивает слева направо, остальные операторы — к числу; Number/parseInt; ?? вместо || для значений по умолчанию; ?.
  **Middle:** алгоритм ==, Object.is.
```

::::

::::test

```quiz
id: test-dynamic
type: choice
part: "Значения и типы"
prompt: Что значит «динамическая типизация» в JavaScript?
options:
  - "Тип есть у значения, а не у переменной: одна переменная может хранить значения разных типов"
  - "Типов в языке нет"
  - "Типы проверяются при компиляции"
  - "Тип нельзя узнать во время выполнения"
answer: 0
explain: |
  Поэтому многие ошибки типов в JavaScript обнаруживаются только при выполнении; TypeScript добавляет проверку заранее.
```

```quiz
id: test-primitive-copy
type: output
lang: javascript
part: "Значения и типы"
prompt: Что выведет код?
code: |
  let a = "кот";
  let b = a;
  b += "ик";
  const x = { n: 1 };
  const y = x;
  y.n = 2;
  console.log(a, x.n);
answer: "кот 2"
explain: |
  Примитивы копируются значением, объекты — ссылкой: `x` и `y` указывают на один объект.
```

```quiz
id: test-div-zero
type: output
lang: javascript
part: "Значения и типы"
prompt: Что выведет код?
code: |
  console.log(1 / 0, -1 / 0);
answer: "Infinity -Infinity"
explain: |
  Деление на ноль в JavaScript не бросает исключение, а возвращает бесконечность.
```

```quiz
id: test-safe-int
type: choice
part: "Значения и типы"
prompt: Сервер присылает id заказа 9007199254740993 как число в JSON. Что может пойти не так?
options:
  - "Число больше Number.MAX_SAFE_INTEGER, и JavaScript округлит его до соседнего: id станет неверным"
  - "JSON не поддерживает числа"
  - "Ничего"
  - "Браузер выбросит исключение"
answer: 0
explain: |
  Большие id передают строкой или используют `bigint`.
```

```quiz
id: test-const-reassign
type: choice
part: "Переменные и область видимости"
prompt: Что произойдёт при выполнении const total = 0; total = 5;?
options:
  - "TypeError: присвоение константе"
  - "total станет 5"
  - "total останется 0 без ошибки"
  - "SyntaxError при загрузке файла"
answer: 0
explain: |
  Переменную `const` нельзя переприсвоить.
```

```quiz
id: test-block-scope
type: output
lang: javascript
part: "Переменные и область видимости"
prompt: Что выведет код?
code: |
  let x = 1;
  if (true) {
    let x = 2;
  }
  var y = 1;
  if (true) {
    var y = 2;
  }
  console.log(x, y);
answer: "1 2"
explain: |
  `let` внутри блока — новая переменная, внешняя не меняется. `var` блоков не замечает: это та же переменная.
```

```quiz
id: test-strict
type: choice
part: "Переменные и область видимости"
prompt: Что даёт строгий режим ("use strict") при присваивании необъявленной переменной?
options:
  - "ReferenceError вместо тихого создания глобальной переменной"
  - "Переменная создаётся как let"
  - "Ничего не меняется"
  - "Предупреждение в консоли"
answer: 0
explain: |
  Опечатка в имени переменной без строгого режима создаёт глобальную переменную — трудноуловимая ошибка.
```

```quiz
id: test-truthy-array
type: output
lang: javascript
part: "Сравнение и приведение"
prompt: Что выведет код?
code: |
  const items = [];
  console.log(items ? "есть" : "нет", items.length ? "есть" : "нет");
answer: "есть нет"
explain: |
  Любой объект, включая пустой массив, истинен. Проверять нужно `length`.
```

```quiz
id: test-number-convert
type: output
lang: javascript
part: "Сравнение и приведение"
prompt: Что выведет код?
code: |
  console.log(Number(""), Number("42px"), parseInt("42px"));
answer: "0 NaN 42"
explain: |
  `Number` требует, чтобы вся строка была числом (пустая строка — 0), `parseInt` читает цифры с начала и останавливается.
```

```quiz
id: test-minus
type: output
lang: javascript
part: "Сравнение и приведение"
prompt: Что выведет код?
code: |
  console.log("10" - "4", "10" + 4 - 4);
answer: "6 100"
explain: |
  `-` приводит к числам. Во втором выражении сначала склейка `"104"`, потом вычитание: 104 − 4 = 100.
```

```quiz
id: test-optional-chain
type: output
lang: javascript
part: "Сравнение и приведение"
prompt: Что выведет код?
code: |
  const order = { customer: null };
  console.log(order.customer?.email);
answer: "undefined"
explain: |
  `?.` останавливается на `null` и возвращает `undefined` вместо `TypeError`.
```

```quiz
id: test-object-is
type: output
lang: javascript
part: "Сравнение и приведение"
level: middle
prompt: Что выведет код?
code: |
  console.log(Object.is(NaN, NaN), Object.is(0, -0));
answer: "true false"
explain: |
  `Object.is` отличается от `===` ровно в двух местах: NaN равен себе, а 0 и −0 различаются.
```

```quiz
id: test-loose-null-zero
type: output
lang: javascript
part: "Сравнение и приведение"
level: middle
prompt: Что выведет код?
code: |
  console.log(null == 0, null >= 0);
answer: "false true"
explain: |
  `==` для `null` особый: он равен только `undefined`. А `>=` приводит `null` к числу 0, и 0 ≥ 0. Ещё одна причина избегать нестрогих сравнений.
```

::::
