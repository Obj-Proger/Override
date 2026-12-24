---
id: fe.js.objects
title: Объекты, массивы и классы
level: junior
tracks: [frontend, fullstack]
minutes: 45
order: 3
requires: [fe.js.functions]
quickCheck: [shallow-copy, array-methods, prototype-chain, sort-numbers]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-copy
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const original = { name: "Аня", tags: ["js"] };
  const copy = { ...original };
  copy.name = "Боб";
  copy.tags.push("css");
  console.log(original.name, original.tags.length);
answer: "Аня 2"
explain: |
  Spread копирует только верхний уровень: `name` скопировался, а `tags` — это ссылка на тот же массив. Поверхностные копии — частый источник ошибок с состоянием во фронтенде.
```

::::

::::part Объекты и копирование

### Объект — набор свойств

```javascript
const user = {
  name: "Аня",
  age: 25,
  "home city": "Казань",  // ключ с пробелом — в кавычках
  greet() { return `Привет, ${this.name}`; },
};
user.name;                // точечная запись
user["home city"];        // квадратные скобки: любой ключ или ключ из переменной
user.email = "a@b.ru";    // свойства добавляются на лету
delete user.age;
"name" in user;           // true
```

Ключи объекта — строки (или символы). Обращение к несуществующему свойству даёт `undefined`, а не ошибку.

Короткие записи:

```javascript
const name = "Аня", age = 25;
const u = { name, age };       // то же, что { name: name, age: age }
const key = "role";
const v = { [key]: "admin" };  // вычисляемый ключ: { role: "admin" }
```

### Деструктуризация и spread

```javascript
const { name, age = 18, address: { city } = {} } = user;  // из объекта, со значениями по умолчанию
const [first, , third, ...rest] = [1, 2, 3, 4, 5];        // из массива, пропуск и остаток
const merged = { ...defaults, ...options };               // слияние: правые перекрывают левые
const all = [...a, ...b];                                 // склейка массивов
function draw({ x = 0, y = 0 } = {}) {}                   // деструктуризация параметров
```

### Ссылки и копии

Объекты передаются по ссылке. Присваивание `b = a` не копирует объект — обе переменные указывают на один.

- **Поверхностная копия** — `{ ...obj }`, `Object.assign({}, obj)`, `[...arr]`, `arr.slice()`: копируется только верхний уровень, вложенные объекты общие.
- **Глубокая копия** — `structuredClone(obj)`: копирует всё, включая `Map`, `Set`, `Date`, циклические ссылки (но не функции).
- `JSON.parse(JSON.stringify(obj))` — старый способ; теряет `undefined`, функции, превращает `Date` в строку.

Во фронтенде это важно: фреймворки замечают изменения состояния **по смене ссылки**. Изменить массив на месте (`push`) — фреймворк может не заметить; создать новый (`[...items, newItem]`) — заметит.

### Неизменяемость

`Object.freeze(obj)` запрещает менять свойства объекта — тоже **только верхний уровень**. В строгом режиме попытка изменить замороженный объект бросает `TypeError`.

### JSON

```javascript
const text = JSON.stringify({ id: 1, tags: ["a"], created: new Date(0) });
// '{"id":1,"tags":["a"],"created":"1970-01-01T00:00:00.000Z"}'
const data = JSON.parse(text);  // created теперь строка, а не Date
```

`JSON.stringify` пропускает свойства со значением `undefined` и функции. Дату после `parse` нужно превращать обратно сама: `new Date(data.created)`.

```quiz
id: shallow-copy
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const state = { user: { name: "Аня" }, count: 1 };
  const next = { ...state, count: 2 };
  next.user.name = "Боб";
  console.log(state.user.name, state.count);
answer: "Боб 1"
explain: |
  Spread копирует верхний уровень: `count` у копии свой, а `user` — общий объект.
variants:
  - code: |
      const state = { user: { name: "Аня" }, count: 1 };
      const next = structuredClone(state);
      next.user.name = "Боб";
      console.log(state.user.name);
    answer: "Аня"
    explain: |
      `structuredClone` делает глубокую копию: вложенные объекты тоже новые.
```

```quiz
id: destructuring
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const { a, b = 5, c: { d } = { d: 0 } } = { a: 1, b: null };
  console.log(a, b, d);
answer: "1 null 0"
explain: |
  Значение по умолчанию подставляется только для `undefined`, а `b` равно `null`. Свойства `c` нет, поэтому взят объект по умолчанию `{ d: 0 }`.
```

```quiz
id: json-loss
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const text = JSON.stringify({ id: 1, note: undefined, save() {}, tags: [] });
  console.log(text);
answer: '{"id":1,"tags":[]}'
explain: |
  JSON не умеет `undefined` и функции, поэтому такие свойства пропускаются.
```

::::

::::part Массивы

### Методы массивов

| Метод | Что делает | Меняет массив? |
|---|---|---|
| `map(fn)` | новый массив из результатов | нет |
| `filter(fn)` | новый массив из подходящих | нет |
| `reduce(fn, init)` | сворачивает в одно значение | нет |
| `find(fn)`, `findIndex(fn)` | первый подходящий / его индекс (`undefined` / `-1`) | нет |
| `some(fn)`, `every(fn)` | есть ли хоть один / все ли | нет |
| `includes(x)` | есть ли значение | нет |
| `slice(a, b)` | кусок `[a, b)` | нет |
| `concat`, `flat`, `flatMap` | склейка, «распрямление» | нет |
| `push`, `pop`, `shift`, `unshift` | добавить/убрать в конце и начале | **да** |
| `splice(i, n, ...items)` | удалить и вставить | **да** |
| `sort(fn)`, `reverse()` | сортировка, разворот | **да** |
| `toSorted`, `toReversed`, `with` | то же, но новый массив | нет |

`map`/`filter`/`reduce` — аналоги `Select`/`Where`/`Aggregate` из LINQ, но **не ленивые**: каждый вызов сразу создаёт новый массив.

```javascript
const total = cart
  .filter(item => item.inStock)
  .map(item => item.price * item.qty)
  .reduce((sum, x) => sum + x, 0);
```

### Ловушка sort

`sort()` без функции сравнения **сортирует как строки**: `[10, 9, 1].sort()` → `[1, 10, 9]`. Для чисел — `sort((a, b) => a - b)`. И `sort` меняет исходный массив; если нужна копия — `toSorted` или `[...arr].sort(...)`.

### Map и Set

- `Map` — словарь с ключами **любого типа** (объект тоже может быть ключом), сохраняет порядок вставки, есть `size`. Для словаря с динамическими ключами лучше обычного объекта.
- `Set` — множество уникальных значений: `[...new Set(arr)]` убирает повторы.
- Сравнение ключей — как `===` (кроме `NaN`, который равен себе): два разных объекта с одинаковым содержимым — разные ключи.

```javascript
const visits = new Map();
visits.set("/home", (visits.get("/home") ?? 0) + 1);
```

### Перебор

- `for (const x of array)` — значения (работает для массивов, строк, `Map`, `Set`);
- `for (const key in obj)` — ключи объекта (для массивов не используйте: ключи будут строками, попадут и унаследованные);
- `Object.keys(obj)`, `Object.values(obj)`, `Object.entries(obj)` — массивы ключей, значений и пар;
- `Object.fromEntries(pairs)` — обратно в объект.

```quiz
id: array-methods
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const nums = [1, 2, 3, 4, 5];
  const result = nums.filter(n => n % 2 === 1).map(n => n * 10).reduce((a, b) => a + b, 0);
  console.log(result, nums.length);
answer: "90 5"
explain: |
  Нечётные 1, 3, 5 → 10, 30, 50 → сумма 90. `filter`, `map` и `reduce` не меняют исходный массив.
variants:
  - code: |
      const users = [{ name: "Аня", age: 17 }, { name: "Боб", age: 30 }, { name: "Вера", age: 25 }];
      console.log(users.find(u => u.age > 18).name, users.some(u => u.age < 18), users.every(u => u.age < 18));
    answer: "Боб true false"
    explain: |
      `find` возвращает первый подходящий элемент, `some` — есть ли хоть один, `every` — все ли.
```

```quiz
id: sort-numbers
type: output
lang: javascript
prompt: Что выведет код?
code: |
  console.log([10, 9, 1, 100].sort().join(" "));
answer: "1 10 100 9"
explain: |
  Без функции сравнения элементы сортируются как строки: "1" < "10" < "100" < "9". Для чисел нужно `sort((a, b) => a - b)`.
variants:
  - code: |
      const prices = [300, 20, 1000];
      const sorted = prices.sort((a, b) => a - b);
      console.log(prices[0], sorted === prices);
    answer: "20 true"
    explain: |
      `sort` сортирует массив на месте и возвращает его же. Копию даёт `toSorted`.
```

```quiz
id: map-object-keys
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const m = new Map();
  m.set({ id: 1 }, "a");
  m.set({ id: 1 }, "b");
  const s = new Set([1, 1, "1", NaN, NaN]);
  console.log(m.size, s.size);
answer: "2 3"
explain: |
  Два литерала `{ id: 1 }` — разные объекты, значит разные ключи. В множестве: 1, "1" и NaN (NaN в Set равен себе).
```

```quiz
id: splice-vs-slice
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const a = [1, 2, 3, 4, 5];
  const part = a.slice(1, 3);
  const removed = a.splice(1, 2);
  console.log(part.join(""), removed.join(""), a.join(""));
answer: "23 23 145"
explain: |
  `slice(1, 3)` возвращает копию элементов с индексами 1 и 2, не меняя массив. `splice(1, 2)` удаляет два элемента начиная с индекса 1 и меняет массив.
```

::::

::::part Прототипы и классы

### Прототипы

У каждого объекта есть скрытая ссылка на **прототип** — другой объект. Если свойства нет у самого объекта, движок ищет его в прототипе, потом в прототипе прототипа — по **цепочке прототипов** до `null`.

```javascript
const animal = { eats: true, describe() { return `ест: ${this.eats}`; } };
const rabbit = Object.create(animal);  // прототип rabbit — animal
rabbit.jumps = true;
rabbit.eats;                           // true — найдено в прототипе
rabbit.describe();                     // "ест: true", this — rabbit
Object.hasOwn(rabbit, "eats");         // false: свойство не собственное
```

Так работают встроенные методы: `[1, 2].map` берётся из `Array.prototype`, а у `Array.prototype` прототип — `Object.prototype` с `toString` и `hasOwnProperty`.

Запись свойства всегда идёт в сам объект: `rabbit.eats = false` создаст собственное свойство и **затенит** прототипное, а `animal` не изменится.

### Классы

`class` — удобный синтаксис поверх прототипов:

```javascript
class Animal {
  #energy = 10;                                   // приватное поле: доступно только внутри класса
  static count = 0;                               // статическое поле
  constructor(name) {
    this.name = name;
    Animal.count++;
  }
  speak() { return `${this.name} издаёт звук`; }  // метод попадает в Animal.prototype
  get energy() { return this.#energy; }           // геттер
}

class Dog extends Animal {
  speak() { return `${super.speak()}: гав`; }  // переопределение и вызов родителя
}

const d = new Dog("Рекс");
d instanceof Animal;  // true
```

- Методы класса лежат **в прототипе**, а не копируются в каждый объект.
- Конструктор наследника обязан вызвать `super(...)` до обращения к `this`.
- `#поле` — настоящая приватность (в отличие от соглашения с `_`).
- Перегрузки методов, как в C#, нет: последний метод с тем же именем побеждает.

### new

`new Dog("Рекс")`: создаёт пустой объект с прототипом `Dog.prototype`, вызывает конструктор с `this` = этот объект и возвращает его. Вызвать класс без `new` нельзя — `TypeError`.

:::level middle

### Итераторы и генераторы

Объект можно сделать перебираемым `for...of`, если у него есть метод `[Symbol.iterator]`, возвращающий итератор с методом `next()`. Генератор — функция со `*` и `yield` — создаёт итератор сам, как `yield return` в C#:

```javascript
function* range(from, to) {
  for (let i = from; i < to; i++) yield i;
}
[...range(1, 4)];  // [1, 2, 3]
```

Генераторы ленивые: значения вычисляются по запросу, поэтому возможны бесконечные последовательности.

### WeakMap

`WeakMap` держит ключи-объекты **слабо**: если на объект больше нет ссылок, сборщик мусора удалит его вместе с записью. Подходит для кэшей и данных, привязанных к объектам DOM, без утечек памяти. Перебрать `WeakMap` нельзя.

```quiz
id: generator-lazy
type: output
lang: javascript
prompt: Что выведет код?
code: |
  function* naturals() {
    let n = 1;
    while (true) yield n++;
  }
  const it = naturals();
  it.next();
  console.log(it.next().value, it.next().value);
answer: "2 3"
explain: |
  Генератор вычисляет значения по одному при каждом `next()`, поэтому бесконечный цикл внутри не зависает.
```

:::

```quiz
id: prototype-chain
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const base = { greet() { return "привет от " + this.name; }, name: "base" };
  const child = Object.create(base);
  child.name = "child";
  console.log(child.greet(), Object.hasOwn(child, "greet"));
answer: "привет от child false"
explain: |
  `greet` найден в прототипе, но `this` — объект, на котором вызван метод. Собственного свойства `greet` у `child` нет.
variants:
  - code: |
      const base = { count: 1 };
      const child = Object.create(base);
      child.count = 5;
      console.log(base.count, child.count);
    answer: "1 5"
    explain: |
      Запись создаёт собственное свойство у `child`, которое затеняет прототипное; прототип не меняется.
```

```quiz
id: class-super
type: output
lang: javascript
prompt: Что выведет код?
code: |
  class Shape {
    constructor(name) { this.name = name; }
    describe() { return `фигура ${this.name}`; }
  }
  class Circle extends Shape {
    constructor(r) { super("круг"); this.r = r; }
    describe() { return `${super.describe()} радиуса ${this.r}`; }
  }
  console.log(new Circle(2).describe());
answer: "фигура круг радиуса 2"
explain: |
  `super(...)` вызывает конструктор родителя, `super.describe()` — метод родителя.
```

```quiz
id: private-field
type: choice
prompt: "Чем поле #balance отличается от поля _balance в классе JavaScript?"
options:
  - "#balance — настоящее приватное поле, обращение снаружи — синтаксическая ошибка; _balance — только соглашение, поле доступно всем"
  - "Ничем"
  - "_balance нельзя изменить"
  - "#balance — статическое поле"
answer: 0
explain: |
  Приватные поля с `#` появились в языке недавно; до них приватность делали замыканиями или соглашением.
```

::::

::::practice

```quiz
id: group-task
type: code
lang: javascript
prompt: |
  Напишите функции для данных заказов `{ id, customer, total, status }`. `groupBy(items, key)` — объект «значение ключа → массив элементов» (ключ — имя свойства или функция). `summarize(orders)` — по каждому клиенту: `{ customer, count, total }` для заказов со статусом не `"cancelled"`, отсортировано по `total` по убыванию, при равенстве — по имени клиента. `topCustomers(orders, n)` — имена первых `n` клиентов из `summarize`. Исходный массив не меняется.
starter: |
  function groupBy(items, key) {
  }

  function summarize(orders) {
  }

  function topCustomers(orders, n) {
  }
tests: |
  const orders = [
    { id: 1, customer: "Аня", total: 500, status: "paid" },
    { id: 2, customer: "Боб", total: 300, status: "paid" },
    { id: 3, customer: "Аня", total: 200, status: "cancelled" },
    { id: 4, customer: "Вера", total: 800, status: "new" },
    { id: 5, customer: "Боб", total: 500, status: "paid" },
  ];
  const snapshot = JSON.stringify(orders);
  assert.equal(Object.keys(groupBy(orders, "status")), ["paid", "cancelled", "new"]);
  assert.equal(groupBy(orders, o => (o.total >= 500 ? "big" : "small")).small.map(o => o.id), [2, 3]);
  assert.equal(summarize(orders), [
    { customer: "Боб", count: 2, total: 800 },
    { customer: "Вера", count: 1, total: 800 },
    { customer: "Аня", count: 1, total: 500 },
  ]);
  assert.equal(topCustomers(orders, 2), ["Боб", "Вера"]);
  assert.equal(JSON.stringify(orders), snapshot);
solution: |
  function groupBy(items, key) {
    const pick = typeof key === "function" ? key : item => item[key];
    const groups = {};
    for (const item of items) {
      const k = pick(item);
      (groups[k] ??= []).push(item);
    }
    return groups;
  }

  function summarize(orders) {
    const active = orders.filter(o => o.status !== "cancelled");
    return Object.entries(groupBy(active, "customer"))
      .map(([customer, list]) => ({
        customer,
        count: list.length,
        total: list.reduce((sum, o) => sum + o.total, 0),
      }))
      .sort((a, b) => b.total - a.total || a.customer.localeCompare(b.customer));
  }

  function topCustomers(orders, n) {
    return summarize(orders).slice(0, n).map(s => s.customer);
  }
explain: |
  Это та же работа, что `GroupBy`, `Where`, `Select` и `OrderBy` в LINQ. `sort` меняет массив, но здесь он новый — результат `map`, поэтому исходные заказы целы. `b.total - a.total || ...` — сортировка по двум ключам: если разница 0, срабатывает второе сравнение. В современных браузерах есть встроенный `Object.groupBy`.
variants:
  - prompt: |
      Напишите `updateIn(state, path, updater)` — неизменяемое обновление вложенного значения, как в состоянии фронтенд-приложения. `path` — массив ключей (строки для объектов, числа для массивов). Возвращается новый объект, в котором пересозданы только объекты и массивы по пути, а всё остальное — те же ссылки; `updater` получает старое значение и возвращает новое. Исходный `state` не меняется. Отсутствующие объекты по пути создаются как `{}`.
    starter: |
      function updateIn(state, path, updater) {
      }
    tests: |
      const state = {
        user: { name: "Аня", settings: { theme: "light" } },
        cart: { items: [{ id: 1, qty: 1 }, { id: 2, qty: 3 }] },
      };
      const next = updateIn(state, ["cart", "items", 1, "qty"], q => q + 1);
      assert.equal(next.cart.items[1].qty, 4);
      assert.equal(state.cart.items[1].qty, 3);
      assert.ok(next !== state && next.cart !== state.cart && next.cart.items !== state.cart.items);
      assert.ok(Array.isArray(next.cart.items));
      assert.ok(next.user === state.user);
      assert.ok(next.cart.items[0] === state.cart.items[0]);
      const themed = updateIn(state, ["user", "settings", "theme"], () => "dark");
      assert.equal([themed.user.settings.theme, state.user.settings.theme], ["dark", "light"]);
      assert.equal(updateIn({}, ["a", "b"], () => 1), { a: { b: 1 } });
    solution: |
      function updateIn(state, path, updater) {
        if (path.length === 0) return updater(state);
        const [key, ...rest] = path;
        const current = state ?? {};
        const copy = Array.isArray(current) ? [...current] : { ...current };
        copy[key] = updateIn(current[key], rest, updater);
        return copy;
      }
    explain: |
      Фреймворки сравнивают состояние по ссылкам: изменилась ссылка — изменились данные. Поэтому по пути к изменённому значению пересоздаётся каждый уровень, а соседние ветки остаются теми же объектами, и связанные с ними части интерфейса можно не перерисовывать. Глубокое копирование всего состояния сломало бы эту оптимизацию.
```

```quiz
id: class-task
type: code
lang: javascript
prompt: |
  Напишите класс `EventEmitter`: `on(event, handler)` подписывает и возвращает функцию отписки; `once(event, handler)` — подписка на одно срабатывание; `off(event, handler)` снимает обработчик; `emit(event, ...args)` вызывает обработчики в порядке подписки и возвращает их число. Отписка во время `emit` не должна ломать перебор: вызываются все обработчики, подписанные на момент начала `emit`. Хранилище подписок — приватное поле `#handlers` (`Map` событие → массив).
starter: |
  class EventEmitter {
    on(event, handler) {
    }

    once(event, handler) {
    }

    off(event, handler) {
    }

    emit(event, ...args) {
    }
  }
tests: |
  const bus = new EventEmitter();
  const log = [];
  const unsubscribe = bus.on("order", id => log.push(`A${id}`));
  bus.on("order", id => log.push(`B${id}`));
  bus.once("order", id => log.push(`once${id}`));
  assert.equal(bus.emit("order", 1), 3);
  assert.equal(bus.emit("order", 2), 2);
  unsubscribe();
  assert.equal(bus.emit("order", 3), 1);
  assert.equal(log, ["A1", "B1", "once1", "A2", "B2", "B3"]);
  assert.equal(bus.emit("unknown"), 0);

  const self = new EventEmitter();
  const order = [];
  const first = () => { order.push("first"); self.off("x", first); };
  self.on("x", first);
  self.on("x", () => order.push("second"));
  self.emit("x");
  self.emit("x");
  assert.equal(order, ["first", "second", "second"]);
  assert.equal(Object.keys(self), []);
solution: |
  class EventEmitter {
    #handlers = new Map();

    on(event, handler) {
      if (!this.#handlers.has(event)) this.#handlers.set(event, []);
      this.#handlers.get(event).push(handler);
      return () => this.off(event, handler);
    }

    once(event, handler) {
      const wrapper = (...args) => {
        this.off(event, wrapper);
        handler(...args);
      };
      return this.on(event, wrapper);
    }

    off(event, handler) {
      const list = this.#handlers.get(event);
      if (!list) return;
      const index = list.indexOf(handler);
      if (index >= 0) list.splice(index, 1);
    }

    emit(event, ...args) {
      const list = [...(this.#handlers.get(event) ?? [])];
      for (const handler of list) handler(...args);
      return list.length;
    }
  }
explain: |
  `emit` перебирает копию списка: если обработчик отписывается во время перебора, `splice` в исходном массиве сдвинул бы индексы, и следующий обработчик пропустился бы. Стрелка в `on` и `once` сохраняет `this` экземпляра. Приватное поле не видно снаружи, поэтому `Object.keys` пуст. По этому принципу устроены события в Node.js и DOM.
variants:
  - prompt: |
      Напишите класс `LruCache` на основе `Map`: конструктор `(capacity)`; `get(key)` возвращает значение (или `undefined`) и делает ключ самым свежим; `set(key, value)` добавляет или обновляет и делает ключ самым свежим, а при превышении ёмкости удаляет самый давний ключ; `has(key)` — без изменения свежести; геттер `size`; `keys()` — массив ключей от давнего к свежему. Ёмкость меньше 1 — `RangeError`. `Map` хранит ключи в порядке вставки — используйте это.
    starter: |
      class LruCache {
        constructor(capacity) {
        }

        get(key) {
        }

        set(key, value) {
        }

        has(key) {
        }

        get size() {
        }

        keys() {
        }
      }
    tests: |
      const cache = new LruCache(2);
      cache.set("a", 1);
      cache.set("b", 2);
      assert.equal(cache.get("a"), 1);
      cache.set("c", 3);
      assert.equal([cache.has("a"), cache.has("b"), cache.has("c")], [true, false, true]);
      assert.equal(cache.keys(), ["a", "c"]);
      cache.set("a", 10);
      cache.set("d", 4);
      assert.equal(cache.keys(), ["a", "d"]);
      assert.equal(cache.get("a"), 10);
      assert.equal(cache.get("zzz"), undefined);
      assert.equal(cache.size, 2);
      assert.throws(() => new LruCache(0), RangeError);
    solution: |
      class LruCache {
        #map = new Map();
        #capacity;

        constructor(capacity) {
          if (capacity < 1) throw new RangeError("Ёмкость должна быть не меньше 1");
          this.#capacity = capacity;
        }

        get(key) {
          if (!this.#map.has(key)) return undefined;
          const value = this.#map.get(key);
          this.#map.delete(key);
          this.#map.set(key, value);
          return value;
        }

        set(key, value) {
          this.#map.delete(key);
          this.#map.set(key, value);
          if (this.#map.size > this.#capacity) {
            const oldest = this.#map.keys().next().value;
            this.#map.delete(oldest);
          }
        }

        has(key) {
          return this.#map.has(key);
        }

        get size() {
          return this.#map.size;
        }

        keys() {
          return [...this.#map.keys()];
        }
      }
    explain: |
      `Map` перебирает ключи в порядке вставки, поэтому «удалить и вставить заново» переносит ключ в конец, а самый давний всегда первый: `keys().next()`. Все операции — за O(1). В C# для того же понадобились бы словарь и двусвязный список.
```

::::

::::traps

- **Spread и `Object.assign` — поверхностные копии**; глубокая — `structuredClone`.
- **Фреймворки замечают изменения по смене ссылки**: не меняйте состояние на месте.
- **`JSON.stringify` теряет `undefined`, функции**, превращает `Date` в строку.
- **`sort()` без функции сортирует как строки** и меняет массив.
- **`splice` меняет массив, `slice` — нет.**
- **Ключи `Map` и `Set` сравниваются по ссылке.**
- **`for...in` — для ключей объектов**, для массивов — `for...of`.
- **Запись свойства затеняет прототипное**, а не меняет прототип.
- **Конструктор наследника — `super()` до `this`.**

::::

::::summary

```quiz
id: objects-recall
type: recall
prompt: Что нужно знать об объектах, массивах и классах в JavaScript?
answer: |
  **Объекты:** свойства на лету, точка и скобки, короткие записи и вычисляемые ключи; деструктуризация (значения по умолчанию только для undefined), spread и rest; передача по ссылке; поверхностная копия ({...}, slice) vs глубокая (structuredClone); Object.freeze — верхний уровень; JSON.stringify/parse и его потери.
  **Массивы:** map, filter, reduce, find, some/every, includes, slice — не меняют; push/pop/shift/unshift, splice, sort, reverse — меняют; toSorted, with; sort без компаратора — как строки; Map (ключи любого типа, порядок вставки) и Set; for...of, for...in, Object.keys/values/entries/fromEntries.
  **Прототипы:** цепочка поиска свойств, Object.create, собственные и унаследованные (Object.hasOwn), запись затеняет.
  **Классы:** синтаксис над прототипами; методы в prototype; constructor, extends, super, static, геттеры, #приватные поля; new.
  **Middle:** итераторы и генераторы (ленивые), WeakMap для привязки данных к объектам без утечек.
```

::::

::::test

```quiz
id: test-missing-prop
type: output
lang: javascript
part: "Объекты и копирование"
prompt: Что выведет код?
code: |
  const user = { name: "Аня" };
  console.log(user.age, "age" in user);
answer: "undefined false"
explain: |
  Обращение к несуществующему свойству не бросает исключение, а возвращает `undefined`.
```

```quiz
id: test-merge
type: output
lang: javascript
part: "Объекты и копирование"
prompt: Что выведет код?
code: |
  const defaults = { theme: "light", size: 14 };
  const options = { size: 16 };
  const settings = { ...defaults, ...options };
  console.log(settings.theme, settings.size);
answer: "light 16"
explain: |
  При слиянии правые свойства перекрывают левые.
```

```quiz
id: test-freeze
type: output
lang: javascript
part: "Объекты и копирование"
prompt: Что выведет код?
code: |
  const config = Object.freeze({ limits: { max: 10 } });
  config.limits.max = 20;
  console.log(config.limits.max);
answer: "20"
explain: |
  `Object.freeze` замораживает только верхний уровень: вложенный объект по-прежнему изменяем.
```

```quiz
id: test-json-date
type: output
lang: javascript
part: "Объекты и копирование"
prompt: Что выведет код?
code: |
  const copy = JSON.parse(JSON.stringify({ at: new Date(0) }));
  console.log(typeof copy.at);
answer: "string"
explain: |
  Дата сериализуется в строку ISO, а `JSON.parse` не знает, что это была дата.
```

```quiz
id: test-reduce-object
type: output
lang: javascript
part: "Массивы"
prompt: Что выведет код?
code: |
  const words = ["кот", "кит", "пёс"];
  const counts = words.reduce((acc, w) => {
    acc[w[0]] = (acc[w[0]] ?? 0) + 1;
    return acc;
  }, {});
  console.log(JSON.stringify(counts));
answer: '{"к":2,"п":1}'
explain: |
  `reduce` с объектом в качестве начального значения — частый способ посчитать частоты.
```

```quiz
id: test-dedupe
type: output
lang: javascript
part: "Массивы"
prompt: Что выведет код?
code: |
  console.log([...new Set([3, 1, 3, 2, 1])].join(","));
answer: "3,1,2"
explain: |
  `Set` хранит уникальные значения в порядке первого добавления.
```

```quiz
id: test-find-missing
type: output
lang: javascript
part: "Массивы"
prompt: Что выведет код?
code: |
  const list = [5, 8, 12];
  console.log(list.find(x => x > 20), list.findIndex(x => x > 20), list.indexOf(8));
answer: "undefined -1 1"
explain: |
  `find` возвращает `undefined`, когда ничего не нашлось, `findIndex` и `indexOf` — `-1`.
```

```quiz
id: test-for-in-array
type: output
lang: javascript
part: "Массивы"
prompt: Что выведет код?
code: |
  const keys = [];
  for (const k in ["a", "b"]) keys.push(typeof k);
  console.log(keys.join(" "));
answer: "string string"
explain: |
  `for...in` перебирает ключи, а ключи массива — строки "0" и "1". Для значений нужен `for...of`.
```

```quiz
id: test-class-new
type: choice
part: "Прототипы и классы"
prompt: "Что произойдёт при вызове класса без new: const u = User(\"Аня\")?"
options:
  - "TypeError: класс нельзя вызвать как функцию"
  - "Создастся объект"
  - "Вернётся undefined"
  - "Создастся глобальная переменная"
answer: 0
explain: |
  Классы, в отличие от старых функций-конструкторов, защищены от вызова без `new`.
```

```quiz
id: test-methods-prototype
type: output
lang: javascript
part: "Прототипы и классы"
prompt: Что выведет код?
code: |
  class User {
    hello() { return "hi"; }
  }
  const a = new User();
  const b = new User();
  console.log(a.hello === b.hello, Object.hasOwn(a, "hello"));
answer: "true false"
explain: |
  Методы класса лежат в `User.prototype` и общие для всех экземпляров.
```

```quiz
id: test-instanceof
type: output
lang: javascript
part: "Прототипы и классы"
prompt: Что выведет код?
code: |
  class Animal {}
  class Dog extends Animal {}
  const d = new Dog();
  console.log(d instanceof Dog, d instanceof Animal, d instanceof Object);
answer: "true true true"
explain: |
  `instanceof` проверяет, встречается ли прототип класса в цепочке прототипов объекта.
```

```quiz
id: test-generator-spread
type: output
lang: javascript
part: "Прототипы и классы"
level: middle
prompt: Что выведет код?
code: |
  function* evens(limit) {
    for (let i = 0; i <= limit; i += 2) yield i;
  }
  console.log([...evens(6)].join(" "));
answer: "0 2 4 6"
explain: |
  Spread перебирает генератор до конца и собирает значения в массив.
```

```quiz
id: test-weakmap
type: choice
part: "Прототипы и классы"
level: middle
prompt: Чем WeakMap отличается от Map?
options:
  - "Ключи — только объекты, и они держатся слабо: объект без других ссылок удаляется сборщиком мусора вместе с записью; перебрать WeakMap нельзя"
  - "WeakMap быстрее"
  - "WeakMap хранит только строки"
  - "WeakMap нельзя изменять"
answer: 0
explain: |
  Удобно для кэша, привязанного к элементам DOM: удалили элемент — запись исчезла сама.
```

::::
