---
id: fe.js.functions
title: Функции, замыкания и this
level: junior
tracks: [frontend, fullstack]
minutes: 45
order: 2
requires: [fe.js.basics]
quickCheck: [closure-counter, this-lost, arrow-this, bind-call]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-counter
type: output
lang: javascript
prompt: Что выведет код?
code: |
  function makeCounter() {
    let count = 0;
    return () => ++count;
  }
  const next = makeCounter();
  next();
  next();
  console.log(next());
answer: "3"
explain: |
  Функция `makeCounter` уже завершилась, но возвращённая стрелка продолжает видеть её переменную `count`. Это замыкание — одна из основ JavaScript.
```

::::

::::part Функции и замыкания

### Функции — значения

В JavaScript функция — обычный объект: её можно положить в переменную, передать аргументом, вернуть из другой функции. Как делегаты и лямбды в C#, только без отдельных типов.

Три способа записать функцию:

```javascript
function add(a, b) { return a + b; }            // объявление: всплывает целиком
const sub = function (a, b) { return a - b; };  // функциональное выражение
const mul = (a, b) => a * b;                    // стрелочная функция
```

### Параметры

- Аргументов можно передать больше или меньше, чем параметров: недостающие — `undefined`.
- Значения по умолчанию: `function greet(name = "гость") {}`.
- Остаточные параметры: `function sum(...nums) {}` — `nums` будет массивом.
- Функция без `return` возвращает `undefined`.

### Область видимости

Переменная видна в блоке, где объявлена, и во всех вложенных. Поиск имени идёт **изнутри наружу**: сначала текущая функция, потом внешняя и так до глобальной области. Эта цепочка определяется тем, **где функция написана** в коде, а не где вызвана (лексическая область видимости).

### Замыкание

**Замыкание** — функция вместе со ссылкой на переменные области, где она создана. Внутренняя функция продолжает видеть переменные внешней, даже когда внешняя уже завершилась:

```javascript
function makeCounter() {
  let count = 0;  // живёт, пока жива возвращённая функция
  return {
    increment: () => ++count,
    get: () => count,
  };
}
const a = makeCounter();
const b = makeCounter();
a.increment(); a.increment();
b.increment();
// a.get() → 2, b.get() → 1: у каждого вызова makeCounter своя count
```

Замыкания хранят **ссылку на переменную, а не копию значения**: если переменная изменится, функция увидит новое значение.

Для чего используют:

- **приватное состояние**: `count` недоступна снаружи, только через функции;
- **фабрики функций**: `const double = multiplier(2)`;
- **обработчики событий и колбэки**, которым нужен контекст;
- **мемоизация**, `once`, `debounce`.

### Функции высшего порядка

Функция, которая принимает или возвращает функцию, — **функция высшего порядка**. `map`, `filter`, `setTimeout`, `addEventListener` принимают функции.

```javascript
const multiplier = factor => x => x * factor;  // каррирование: по одному аргументу
const triple = multiplier(3);
triple(5);                                     // 15
```

```quiz
id: closure-counter
type: output
lang: javascript
prompt: Что выведет код?
code: |
  function makeCounter() {
    let count = 0;
    return () => ++count;
  }
  const a = makeCounter();
  const b = makeCounter();
  a(); a(); b();
  console.log(a(), b());
answer: "3 2"
explain: |
  Каждый вызов `makeCounter` создаёт свою переменную `count`, и каждая функция помнит свою.
variants:
  - code: |
      let x = 1;
      const read = () => x;
      x = 2;
      console.log(read());
    answer: "2"
    explain: |
      Замыкание хранит ссылку на переменную, а не копию значения в момент создания.
```

```quiz
id: lexical-scope
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const name = "глобальная";
  function show() {
    return name;
  }
  function run() {
    const name = "локальная";
    return show();
  }
  console.log(run());
answer: "глобальная"
explain: |
  Область видимости определяется местом, где функция написана. `show` объявлена снаружи `run`, поэтому видит внешнюю `name`.
```

```quiz
id: missing-args
type: output
lang: javascript
prompt: Что выведет код?
code: |
  function greet(name, greeting = "Привет") {
    return `${greeting}, ${name}`;
  }
  console.log(greet());
answer: "Привет, undefined"
explain: |
  Недостающий аргумент равен `undefined`; ошибки, как в C#, нет. Значение по умолчанию подставляется только для `greeting`.
```

::::

::::part this

### Чему равен this

В C# `this` всегда текущий объект класса. В JavaScript `this` у обычной функции **определяется в момент вызова**, тем, как функцию вызвали:

| Вызов | `this` |
|---|---|
| `obj.method()` | `obj` — объект слева от точки |
| `fn()` — просто функция | `undefined` в строгом режиме (в нестрогом — глобальный объект) |
| `new Fn()` | новый объект |
| `fn.call(x, a, b)`, `fn.apply(x, [a, b])` | `x` |
| `fn.bind(x)` | возвращает функцию, у которой `this` навсегда `x` |
| стрелочная функция | `this` той области, где стрелка **создана** |

### Потеря this

```javascript
const user = {
  name: "Аня",
  hello() { return `Я ${this.name}`; },
};
user.hello();               // "Я Аня"
const f = user.hello;
f();                        // TypeError в строгом режиме: this — undefined
setTimeout(user.hello, 0);  // тоже без this: функцию передали отдельно от объекта
```

Метод, вынутый из объекта, — просто функция: «объект слева от точки» потерялся. Так `this` теряется в колбэках и обработчиках событий. Решения:

- `setTimeout(() => user.hello(), 0)` — вызвать через объект внутри стрелки;
- `setTimeout(user.hello.bind(user), 0)` — привязать `this`.

### Стрелочные функции

У стрелочной функции **нет своего `this`**: она берёт его снаружи, как обычную переменную из замыкания. Поэтому стрелки удобны для колбэков внутри методов:

```javascript
class Timer {
  seconds = 0;
  start() {
    setInterval(() => this.seconds++, 1000);  // this — экземпляр Timer
  }
}
```

С `function () { this.seconds++ }` внутри `setInterval` `this` был бы не тем.

Обратная сторона: стрелка **не годится как метод объекта**, если ей нужен `this` этого объекта:

```javascript
const counter = {
  count: 0,
  inc: () => this.count++,  // this — не counter, а внешняя область
};
```

Также у стрелок нет `arguments`, и их нельзя вызвать с `new`.

### call, apply, bind

```javascript
function introduce(greeting, punctuation) {
  return `${greeting}, я ${this.name}${punctuation}`;
}
const bob = { name: "Боб" };
introduce.call(bob, "Привет", "!");        // аргументы списком
introduce.apply(bob, ["Привет", "!"]);     // аргументы массивом
const bound = introduce.bind(bob, "Хай");  // частичное применение
bound("?");                                // "Хай, я Боб?"
```

`bind` создаёт новую функцию; повторный `bind` её `this` уже не меняет.

```quiz
id: this-lost
type: output
lang: javascript
prompt: Что выведет код?
code: |
  "use strict";
  const user = {
    name: "Аня",
    hello() { return this?.name ?? "нет this"; },
  };
  const f = user.hello;
  console.log(user.hello(), f());
answer: "Аня нет this"
explain: |
  `this` определяется при вызове: у `user.hello()` объект слева от точки — `user`, а `f()` вызвана без объекта, и в строгом режиме `this` равен `undefined`.
variants:
  - code: |
      "use strict";
      const user = {
        name: "Аня",
        hello() { return this?.name ?? "нет this"; },
      };
      const f = user.hello.bind(user);
      console.log(f());
    answer: "Аня"
    explain: |
      `bind` возвращает функцию, у которой `this` навсегда привязан к `user`.
```

```quiz
id: arrow-this
type: output
lang: javascript
prompt: Что выведет код?
code: |
  class Counter {
    count = 0;
    run() {
      [1, 2, 3].forEach(() => this.count++);
      return this.count;
    }
  }
  console.log(new Counter().run());
answer: "3"
explain: |
  Стрелочная функция берёт `this` из метода `run`, где он — экземпляр. С обычной `function` внутри `forEach` `this` был бы `undefined`, и код упал бы.
variants:
  - code: |
      const counter = {
        count: 10,
        isCounterArrow: () => this === counter,
        getMethod() { return this.count; },
      };
      console.log(counter.isCounterArrow(), counter.getMethod());
    answer: "false 10"
    explain: |
      Стрелка не получает `this` от объекта, на котором её вызвали: она берёт его из внешней области, где объявлен литерал объекта. Поэтому стрелки не используют как методы, которым нужен свой объект.
```

```quiz
id: bind-call
type: choice
prompt: Чем call отличается от bind?
options:
  - "call сразу вызывает функцию с заданным this, bind возвращает новую функцию с привязанным this, не вызывая её"
  - "call работает только со стрелками"
  - "bind вызывает функцию дважды"
  - "Это синонимы"
answer: 0
explain: |
  `apply` — как `call`, но аргументы передаются массивом.
variants:
  - prompt: Как передать метод объекта в setTimeout, не потеряв this?
    options:
      - "setTimeout(() => obj.method(), 100) или setTimeout(obj.method.bind(obj), 100)"
      - "setTimeout(obj.method, 100)"
      - "setTimeout(this.method, 100)"
      - "setTimeout(method.call, 100)"
    explain: |
      Переданный отдельно метод теряет связь с объектом. Стрелка или `bind` её сохраняют.
```

::::

::::part Полезные приёмы

### Мемоизация

Мемоизация запоминает результат по аргументам, чтобы не считать повторно:

```javascript
function memoize(fn) {
  const cache = new Map();
  return arg => {
    if (!cache.has(arg)) cache.set(arg, fn(arg));
    return cache.get(arg);
  };
}
```

`cache` живёт в замыкании. Подходит только для **чистых функций** — тех, что для одних аргументов всегда возвращают одно и то же и ничего не меняют снаружи.

### Debounce и throttle

Событие `input` срабатывает на каждую букву, `scroll` — десятки раз в секунду. Отправлять запрос на каждое — расточительно.

- **debounce** — вызвать функцию, только когда события **прекратились** на N мс. Поиск по мере ввода: запрос уходит, когда пользователь перестал печатать.
- **throttle** — вызывать **не чаще** раза в N мс. Обработка прокрутки, перетаскивания.

```javascript
function debounce(fn, ms) {
  let timer;
  return (...args) => {
    clearTimeout(timer);  // каждое новое событие отменяет предыдущий таймер
    timer = setTimeout(() => fn(...args), ms);
  };
}
```

### IIFE и модули

**IIFE** (immediately invoked function expression) — функция, вызванная сразу: `(() => { /* ... */ })()`. Раньше так создавали закрытую область видимости. Сейчас ту же задачу решают **модули**: у каждого файла с `import`/`export` своя область, наружу видно только экспортированное.

```javascript
// cart.js
const items = [];  // не видна другим файлам
export function add(item) { items.push(item); }
export function count() { return items.length; }

// app.js
import { add, count } from "./cart.js";
```

:::level middle

### Замыкания и память

Замыкание держит переменные внешней функции, пока живо само. Обработчик события, подписанный и не снятый, держит всё, что он захватил: большие массивы, элементы DOM. Это частая утечка памяти в одностраничных приложениях. Решение — снимать обработчики (`removeEventListener`, `AbortController`), а в фреймворках — функция очистки при удалении компонента.

### Каррирование и композиция

```javascript
const compose = (...fns) => x => fns.reduceRight((acc, fn) => fn(acc), x);
const slugify = compose(s => s.replace(/\s+/g, "-"), s => s.toLowerCase(), s => s.trim());
slugify("  Hello World ");  // "hello-world"
```

Композиция собирает функцию из маленьких чистых шагов. `reduceRight` применяет функции справа налево, как в математической записи f(g(x)).

```quiz
id: listener-leak
type: choice
prompt: Компонент при создании подписывается на window.addEventListener("resize", handler) и никогда не отписывается. Что произойдёт, если компонент создавать и удалять много раз?
options:
  - "Обработчики накопятся, каждый держит в памяти всё, что захватило его замыкание, и все будут срабатывать"
  - "Браузер сам удалит обработчики вместе с компонентом"
  - "Ничего, обработчики не занимают память"
  - "Второй вызов addEventListener заменит первый"
answer: 0
explain: |
  `window` живёт всё время, и он держит ссылки на обработчики, а те — на захваченные данные.
```

:::

```quiz
id: debounce-vs-throttle
type: choice
prompt: Поиск должен отправлять запрос, когда пользователь перестал печатать на 300 мс. Что нужно?
options:
  - "debounce"
  - "throttle"
  - "memoize"
  - "bind"
answer: 0
explain: |
  `debounce` ждёт паузы, `throttle` ограничивает частоту: при throttle запросы шли бы во время ввода раз в 300 мс.
variants:
  - prompt: Обработчик прокрутки обновляет индикатор прочитанного. Он должен срабатывать во время прокрутки, но не чаще раза в 100 мс. Что нужно?
    options:
      - "throttle"
      - "debounce"
      - "memoize"
      - "once"
    explain: |
      `debounce` сработал бы только после остановки прокрутки, а индикатор должен двигаться во время неё.
```

```quiz
id: memo-pure
type: choice
prompt: Почему мемоизировать можно только чистые функции?
options:
  - "Результат нечистой функции зависит не только от аргументов, и сохранённое значение станет неверным"
  - "Нечистые функции нельзя передать аргументом"
  - "Map не умеет хранить их результаты"
  - "Это ограничение строгого режима"
answer: 0
explain: |
  Функция, которая читает текущее время или делает запрос, для одних аргументов возвращает разные результаты.
```

```quiz
id: module-scope
type: choice
prompt: Чем модуль (файл с import/export) отличается от обычного скрипта в плане переменных?
options:
  - "У модуля своя область видимости: его переменные не попадают в глобальную, наружу видно только экспортированное"
  - "В модуле нельзя объявлять переменные"
  - "Все переменные модуля глобальные"
  - "Ничем"
answer: 0
explain: |
  Ещё модули всегда в строгом режиме и выполняются как `defer`.
```

::::

::::practice

```quiz
id: memo-task
type: code
lang: javascript
prompt: |
  Напишите `memoize(fn)` — функция с кэшем результатов. Ключ кэша — аргументы, преобразованные `JSON.stringify(args)`, так что работают несколько аргументов. У возвращённой функции есть свойство `cache` — объект `Map` с кэшем. И `once(fn)` — функция, которая вызывает `fn` только при первом вызове, а дальше возвращает тот же результат; если первый вызов бросил исключение, следующий вызов пробует снова.
starter: |
  function memoize(fn) {
  }

  function once(fn) {
  }
tests: |
  let calls = 0;
  const slowSquare = memoize(x => { calls++; return x * x; });
  assert.equal([slowSquare(4), slowSquare(4), slowSquare(5)], [16, 16, 25]);
  assert.equal(calls, 2);
  assert.equal(slowSquare.cache.size, 2);

  const add = memoize((a, b) => a + b);
  assert.equal([add(1, 2), add(2, 1)], [3, 3]);
  assert.equal(add.cache.size, 2);

  let inits = 0;
  const init = once(() => ++inits);
  assert.equal([init(), init(), init()], [1, 1, 1]);

  let attempts = 0;
  const flaky = once(() => { if (++attempts === 1) throw new Error("сеть"); return "ok"; });
  assert.throws(() => flaky(), /сеть/);
  assert.equal([flaky(), flaky(), attempts], ["ok", "ok", 2]);
solution: |
  function memoize(fn) {
    const cache = new Map();
    const memoized = (...args) => {
      const key = JSON.stringify(args);
      if (!cache.has(key)) cache.set(key, fn(...args));
      return cache.get(key);
    };
    memoized.cache = cache;
    return memoized;
  }

  function once(fn) {
    let done = false;
    let result;
    return (...args) => {
      if (!done) {
        result = fn(...args);
        done = true;
      }
      return result;
    };
  }
explain: |
  Кэш и флаг живут в замыканиях: снаружи до них не добраться, а у каждой обёрнутой функции они свои. В `once` флаг ставится только после успешного вызова, поэтому исключение не «запоминается». `JSON.stringify` как ключ не различает, например, `undefined` и `null` в массиве — для учебной задачи этого достаточно.
variants:
  - prompt: |
      Напишите `curry(fn)` — каррирование: функцию от `fn.length` аргументов можно вызывать по одному или группами: `curry((a, b, c) => a + b + c)(1)(2)(3)`, `(1, 2)(3)` и `(1)(2, 3)` дают 6. Когда набралось `fn.length` аргументов, вызывается `fn`. И `compose(...fns)` — композиция справа налево: `compose(f, g)(x)` — это `f(g(x))`; без функций возвращает аргумент как есть.
    starter: |
      function curry(fn) {
      }

      function compose(...fns) {
      }
    tests: |
      const sum3 = curry((a, b, c) => a + b + c);
      assert.equal([sum3(1)(2)(3), sum3(1, 2)(3), sum3(1)(2, 3), sum3(1, 2, 3)], [6, 6, 6, 6]);
      const addOne = sum3(1);
      assert.equal([addOne(1)(1), addOne(10)(10)], [3, 21]);

      const slug = compose(s => s.replaceAll(" ", "-"), s => s.toLowerCase(), s => s.trim());
      assert.equal(slug("  Hello World "), "hello-world");
      assert.equal(compose()(42), 42);
    solution: |
      function curry(fn) {
        const collect = (...args) =>
          args.length >= fn.length ? fn(...args) : (...more) => collect(...args, ...more);
        return collect;
      }

      function compose(...fns) {
        return x => fns.reduceRight((acc, f) => f(acc), x);
      }
    explain: |
      Каждый частичный вызов возвращает новую функцию, которая в замыкании держит уже собранные аргументы. Поэтому `addOne` можно использовать много раз: вызовы не мешают друг другу. `fn.length` — число объявленных параметров функции (без параметров по умолчанию и остаточных).
```

```quiz
id: debounce-task
type: code
lang: javascript
prompt: |
  Напишите `debounce(fn, ms)` — вызвать `fn` с аргументами последнего вызова, когда с последнего вызова прошло `ms` миллисекунд. У возвращённой функции есть метод `cancel()`, отменяющий отложенный вызов, и `flush()`, выполняющий его немедленно (если он есть). Время в тестах виртуальное: `clock.tick(ms)` продвигает часы.
starter: |
  function debounce(fn, ms) {
  }
tests: |
  const calls = [];
  const search = debounce(q => calls.push(q), 300);
  search("к"); search("ко"); search("кот");
  clock.tick(299);
  assert.equal(calls, []);
  clock.tick(1);
  assert.equal(calls, ["кот"]);

  search("соба");
  clock.tick(200);
  search("собака");
  clock.tick(200);
  assert.equal(calls, ["кот"]);
  clock.tick(100);
  assert.equal(calls, ["кот", "собака"]);

  search("отмена");
  search.cancel();
  clock.tick(1000);
  assert.equal(calls.length, 2);

  search("сразу");
  search.flush();
  assert.equal(calls[2], "сразу");
  clock.tick(1000);
  assert.equal(calls.length, 3);
solution: |
  function debounce(fn, ms) {
    let timer = null;
    let lastArgs;

    const debounced = (...args) => {
      lastArgs = args;
      clearTimeout(timer);
      timer = setTimeout(() => {
        timer = null;
        fn(...lastArgs);
      }, ms);
    };

    debounced.cancel = () => {
      clearTimeout(timer);
      timer = null;
    };

    debounced.flush = () => {
      if (timer === null) return;
      debounced.cancel();
      fn(...lastArgs);
    };

    return debounced;
  }
explain: |
  Каждый вызов переносит таймер, поэтому функция срабатывает только после паузы. `flush` нужен, например, чтобы отправить последний ввод при уходе со страницы, а `cancel` — чтобы не вызывать функцию после удаления компонента. Таймер и аргументы — в замыкании.
variants:
  - prompt: |
      Напишите `throttle(fn, ms)` — вызывать `fn` не чаще раза в `ms` миллисекунд. Первый вызов выполняется сразу. Вызовы в течение `ms` после выполнения не теряются: по окончании интервала `fn` выполняется ещё раз с аргументами последнего из них (и начинается новый интервал). Время в тестах виртуальное: `clock.tick(ms)` продвигает часы, `Date.now()` идёт по ним.
    starter: |
      function throttle(fn, ms) {
      }
    tests: |
      const calls = [];
      const onScroll = throttle(y => calls.push(y), 100);
      onScroll(0);
      assert.equal(calls, [0]);
      onScroll(10); onScroll(20); onScroll(30);
      assert.equal(calls, [0]);
      clock.tick(100);
      assert.equal(calls, [0, 30]);
      clock.tick(50);
      onScroll(40);
      assert.equal(calls, [0, 30]);
      clock.tick(50);
      assert.equal(calls, [0, 30, 40]);
      clock.tick(500);
      onScroll(50);
      assert.equal(calls, [0, 30, 40, 50]);
    solution: |
      function throttle(fn, ms) {
        let last = -Infinity;
        let timer = null;
        let pendingArgs = null;

        const run = args => {
          last = Date.now();
          fn(...args);
        };

        return (...args) => {
          const wait = last + ms - Date.now();
          if (wait <= 0 && timer === null) {
            run(args);
            return;
          }
          pendingArgs = args;
          if (timer === null) {
            timer = setTimeout(() => {
              timer = null;
              run(pendingArgs);
            }, Math.max(0, wait));
          }
        };
      }
    explain: |
      В отличие от `debounce`, `throttle` срабатывает и во время непрерывной серии событий — раз в интервал. Последний вызов серии не теряется: иначе индикатор прокрутки мог бы остановиться не на последней позиции. Время последнего выполнения хранится в замыкании.
```

::::

::::traps

- **Замыкание хранит ссылку на переменную**, а не снимок значения.
- **Область видимости — где функция написана**, не где вызвана.
- **`this` обычной функции определяется вызовом**: вынутый метод теряет объект.
- **Стрелка берёт `this` снаружи** — хороша для колбэков, плоха как метод объекта.
- **Метод в `setTimeout` или обработчике — без `this`**: стрелка или `bind`.
- **Повторный `bind` не меняет `this`.**
- **Мемоизировать можно только чистые функции.**
- **Неснятые обработчики держат замыкания в памяти.**

::::

::::summary

```quiz
id: functions-recall
type: recall
prompt: Что нужно знать о функциях, замыканиях и this?
answer: |
  **Функции:** значения; объявление (всплывает), выражение, стрелка; лишние/недостающие аргументы, значения по умолчанию, ...rest; без return — undefined.
  **Замыкания:** лексическая область видимости; функция помнит переменные места создания (ссылки, не копии); приватное состояние, фабрики, колбэки, memoize/once/debounce; функции высшего порядка, каррирование.
  **this:** определяется вызовом: obj.method() → obj, fn() → undefined (strict), new → новый объект, call/apply/bind; вынутый метод теряет this; стрелка берёт this снаружи — для колбэков, не для методов объекта.
  **Приёмы:** мемоизация только чистых функций; debounce (после паузы) и throttle (не чаще раза в N мс); IIFE и модули.
  **Middle:** замыкания и утечки через неснятые обработчики; композиция функций.
```

::::

::::test

```quiz
id: test-first-class
type: choice
part: "Функции и замыкания"
prompt: Что значит «функции в JavaScript — значения первого класса»?
options:
  - "Функцию можно хранить в переменной, передавать аргументом и возвращать из другой функции"
  - "Функции выполняются первыми"
  - "Функции нельзя изменять"
  - "Функции бывают только глобальными"
answer: 0
explain: |
  На этом построены колбэки, обработчики событий и методы массивов.
```

```quiz
id: test-rest
type: output
lang: javascript
part: "Функции и замыкания"
prompt: Что выведет код?
code: |
  function sum(...nums) {
    return nums.reduce((a, b) => a + b, 0);
  }
  console.log(sum(), sum(1, 2, 3));
answer: "0 6"
explain: |
  Остаточный параметр собирает аргументы в массив; без аргументов массив пустой, и `reduce` вернёт начальное значение.
```

```quiz
id: test-private
type: output
lang: javascript
part: "Функции и замыкания"
prompt: Что выведет код?
code: |
  function createAccount() {
    let balance = 100;
    return { deposit: x => (balance += x), balance };
  }
  const acc = createAccount();
  acc.deposit(50);
  console.log(acc.balance);
answer: "100"
explain: |
  В объект попало значение `balance` в момент создания — число 100. Функция `deposit` меняет переменную в замыкании, а свойство объекта остаётся прежним.
```

```quiz
id: test-hof
type: output
lang: javascript
part: "Функции и замыкания"
prompt: Что выведет код?
code: |
  const multiplier = factor => x => x * factor;
  const double = multiplier(2);
  const triple = multiplier(3);
  console.log(double(5), triple(5));
answer: "10 15"
explain: |
  Каждая возвращённая функция помнит свой `factor`.
```

```quiz
id: test-this-method
type: output
lang: javascript
part: "this"
prompt: Что выведет код?
code: |
  const a = { name: "A", who() { return this.name; } };
  const b = { name: "B" };
  b.who = a.who;
  console.log(a.who(), b.who());
answer: "A B"
explain: |
  `this` — объект слева от точки при вызове, а не объект, где функцию написали.
```

```quiz
id: test-call
type: output
lang: javascript
part: "this"
prompt: Что выведет код?
code: |
  function label(prefix) {
    return prefix + this.title;
  }
  console.log(label.call({ title: "Книга" }, "№ "));
answer: "№ Книга"
explain: |
  `call` вызывает функцию с заданным `this` и аргументами списком.
```

```quiz
id: test-double-bind
type: output
lang: javascript
part: "this"
prompt: Что выведет код?
code: |
  function name() {
    return this.n;
  }
  const f = name.bind({ n: 1 }).bind({ n: 2 });
  console.log(f());
answer: "1"
explain: |
  Функция, созданная `bind`, игнорирует последующие попытки сменить `this`.
```

```quiz
id: test-arrow-new
type: choice
part: "this"
prompt: Чего нет у стрелочной функции по сравнению с обычной?
options:
  - "Своего this и arguments, и её нельзя вызвать с new"
  - "Параметров по умолчанию"
  - "Возможности вернуть значение"
  - "Доступа к внешним переменным"
answer: 0
explain: |
  Стрелки задумывались как короткие функции-колбэки, без собственного контекста.
```

```quiz
id: test-memo-cache
type: output
lang: javascript
part: "Полезные приёмы"
prompt: Что выведет код?
code: |
  let calls = 0;
  const cache = new Map();
  const slow = x => {
    if (!cache.has(x)) { calls++; cache.set(x, x * 2); }
    return cache.get(x);
  };
  slow(1); slow(2); slow(1); slow(1);
  console.log(calls);
answer: "2"
explain: |
  Функция по-настоящему считала только для 1 и 2, остальное взято из кэша.
```

```quiz
id: test-iife
type: choice
part: "Полезные приёмы"
prompt: Для чего раньше использовали IIFE — (function () { ... })()?
options:
  - "Чтобы создать закрытую область видимости и не засорять глобальную"
  - "Чтобы ускорить выполнение"
  - "Чтобы функция выполнялась дважды"
  - "Чтобы вызвать функцию асинхронно"
answer: 0
explain: |
  Сейчас эту задачу решают модули.
```

```quiz
id: test-debounce-input
type: choice
part: "Полезные приёмы"
prompt: Пользователь печатает «ноутбук» с паузами меньше 300 мс между буквами. Сколько запросов отправит поиск с debounce на 300 мс?
options:
  - "Один, после последней буквы"
  - "Семь, по одному на букву"
  - "Ни одного"
  - "Два"
answer: 0
explain: |
  Каждая буква переносит таймер, и он срабатывает только после паузы.
```

```quiz
id: test-compose
type: output
lang: javascript
part: "Полезные приёмы"
level: middle
prompt: Что выведет код?
code: |
  const compose = (...fns) => x => fns.reduceRight((acc, fn) => fn(acc), x);
  const f = compose(x => x + 1, x => x * 10);
  console.log(f(2));
answer: "21"
explain: |
  Композиция применяет функции справа налево: сначала 2 × 10 = 20, потом + 1.
```

```quiz
id: test-closure-memory
type: choice
part: "Полезные приёмы"
level: middle
prompt: Как правильно подписываться на события окна в компоненте, который может быть удалён?
options:
  - "Снимать обработчик при удалении компонента: removeEventListener с той же функцией или abort у AbortController"
  - "Подписываться заново при каждой отрисовке"
  - "Использовать стрелочную функцию — она снимается сама"
  - "Подписываться через setTimeout"
answer: 0
explain: |
  `removeEventListener` требует ту же самую функцию, поэтому её сохраняют в переменной.
```

::::
