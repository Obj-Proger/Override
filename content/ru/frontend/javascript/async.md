---
id: fe.js.async
title: Event loop, промисы и async/await
level: junior
tracks: [frontend, fullstack]
minutes: 50
order: 4
requires: [fe.js.objects]
quickCheck: [event-loop-order, promise-all, await-sequential, async-returns]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-timeout-zero
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const log = [];
  setTimeout(() => log.push("таймер"), 0);
  log.push("синхронно");
  setTimeout(() => console.log(log.join(" ")), 10);
answer: "синхронно таймер"
explain: |
  Даже таймер на 0 мс не выполняется сразу: его колбэк ставится в очередь и ждёт, пока закончится текущий код. Почему так — объясняет event loop.
```

::::

::::part Event loop

### Один поток

JavaScript в браузере выполняется в **одном потоке**: в каждый момент работает только один фрагмент кода. Пока выполняется долгий цикл, страница не реагирует на клики и не перерисовывается.

При этом браузер умеет ждать сеть, таймеры и события «в фоне» — это делают его внутренние механизмы, а не ваш код. Когда ожидание закончилось, браузер ставит **колбэк в очередь**, и тот выполнится, когда поток освободится.

### Как устроен event loop

1. Выполняется синхронный код (**стек вызовов**), пока не опустеет.
2. Выполняются **все микрозадачи**: колбэки промисов (`then`, `catch`, продолжения после `await`), `queueMicrotask`. Микрозадачи, добавленные по ходу, тоже выполняются в этом же шаге.
3. Браузер может перерисовать страницу.
4. Берётся **одна макрозадача** из очереди: колбэк таймера, событие, ответ сети. Затем снова шаг 2.

Главное правило: **микрозадачи (промисы) выполняются раньше следующей макрозадачи (таймера)**.

```javascript
console.log("1");
setTimeout(() => console.log("4 — макрозадача"), 0);
Promise.resolve().then(() => console.log("3 — микрозадача"));
console.log("2");
// 1, 2, 3, 4
```

### Последствия

- `setTimeout(fn, 0)` означает «как можно скорее, но после текущего кода и всех микрозадач».
- Задержка таймера — **минимальная**, а не точная: если поток занят, колбэк подождёт.
- Тяжёлое вычисление блокирует интерфейс. Его разбивают на части или выносят в **Web Worker** — отдельный поток без доступа к DOM.

```quiz
id: event-loop-order
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const log = [];
  setTimeout(() => log.push("A"), 0);
  Promise.resolve().then(() => log.push("B"));
  log.push("C");
  setTimeout(() => console.log(log.join("")), 10);
answer: "CBA"
explain: |
  Сначала синхронный код (C), затем все микрозадачи (B — колбэк промиса), и только потом макрозадача-таймер (A).
variants:
  - code: |
      const log = [];
      setTimeout(() => log.push("1"), 0);
      queueMicrotask(() => log.push("2"));
      Promise.resolve().then(() => {
        log.push("3");
        queueMicrotask(() => log.push("4"));
      });
      log.push("5");
      setTimeout(() => console.log(log.join("")), 10);
    answer: "52341"
    explain: |
      После синхронного кода (5) выполняются все микрозадачи, включая добавленные по ходу (2, 3, 4), и только потом таймер (1).
```

```quiz
id: blocking-loop
type: choice
prompt: Обработчик клика 3 секунды считает в цикле большой отчёт. Что видит пользователь?
options:
  - "Страница зависает на 3 секунды: не реагирует на клики и не перерисовывается, потому что поток один"
  - "Отчёт считается в фоне, страница работает"
  - "Браузер прервёт цикл через секунду"
  - "Ничего не заметно"
answer: 0
explain: |
  Долгие вычисления выносят в Web Worker или разбивают на части с паузами.
```

```quiz
id: timeout-min
type: choice
prompt: Что гарантирует setTimeout(fn, 100)?
options:
  - "Что fn выполнится не раньше чем через 100 мс; если поток занят, позже"
  - "Что fn выполнится ровно через 100 мс"
  - "Что fn выполнится в отдельном потоке"
  - "Что fn выполнится раньше всех промисов"
answer: 0
explain: |
  Колбэк таймера — макрозадача: он ждёт, пока освободится поток и выполнятся микрозадачи.
```

::::

::::part Промисы

### Что такое промис

**Промис** (`Promise`) — объект, представляющий результат, который будет позже. Аналог `Task` в C#. Состояния:

- **pending** — ожидание;
- **fulfilled** — выполнен со значением;
- **rejected** — отклонён с ошибкой.

Из pending промис переходит в одно из конечных состояний **один раз** и больше не меняется.

```javascript
const delay = ms => new Promise(resolve => setTimeout(resolve, ms));

const p = new Promise((resolve, reject) => {
  // функция-исполнитель запускается сразу, синхронно
  if (Math.random() > 0.5) resolve("успех");
  else reject(new Error("неудача"));
});
```

### then, catch, finally

```javascript
fetchUser(1)
  .then(user => fetchOrders(user.id))  // вернули промис — следующий then дождётся его
  .then(orders => orders.length)       // вернули значение — следующий then получит его
  .catch(error => 0)                   // ошибка на любом шаге выше
  .finally(() => hideSpinner());       // в любом случае
```

- `then` **всегда возвращает новый промис** — поэтому вызовы складываются в цепочку.
- Если колбэк возвращает промис, цепочка его дожидается — это «распрямление».
- Исключение внутри `then` превращается в отклонённый промис и уходит в ближайший `catch`.
- После `catch`, который вернул значение, цепочка снова идёт успешно.
- Колбэки `then` выполняются **асинхронно** (микрозадачей), даже если промис уже выполнен.

### Комбинаторы

| Метод | Результат |
|---|---|
| `Promise.all([p1, p2])` | массив результатов в том же порядке; отклоняется при **первой** ошибке |
| `Promise.allSettled([...])` | ждёт все, возвращает `{ status, value / reason }` для каждого |
| `Promise.race([...])` | результат или ошибка **первого завершившегося** |
| `Promise.any([...])` | первый **успешный**; ошибка, только если отклонились все |

`Promise.all` — для параллельных запросов, которые нужны все. `allSettled` — когда часть может упасть, и это нормально. `race` — для тайм-аута: `Promise.race([fetch(url), delay(5000).then(() => { throw new Error("тайм-аут"); })])`.

### Необработанные ошибки

Отклонённый промис без `catch` даёт в консоли «Uncaught (in promise)», а ошибка теряется для логики приложения. В конце каждой цепочки должна быть обработка.

```quiz
id: promise-all
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const delay = (ms, v) => new Promise(r => setTimeout(() => r(v), ms));
  const result = await Promise.all([delay(30, "a"), delay(10, "b"), "c"]);
  console.log(result.join(""));
answer: "abc"
explain: |
  `Promise.all` возвращает результаты в порядке входного массива, а не в порядке завершения. Обычные значения считаются уже выполненными промисами.
variants:
  - code: |
      const delay = (ms, v) => new Promise(r => setTimeout(() => r(v), ms));
      const first = await Promise.race([delay(30, "медленный"), delay(10, "быстрый")]);
      console.log(first);
    answer: "быстрый"
    explain: |
      `race` возвращает результат первого завершившегося промиса.
  - code: |
      const results = await Promise.allSettled([Promise.resolve(1), Promise.reject(new Error("x"))]);
      console.log(results.map(r => r.status).join(" "));
    answer: "fulfilled rejected"
    explain: |
      `allSettled` не отклоняется: он ждёт все промисы и сообщает статус каждого.
```

```quiz
id: then-chain
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const value = await Promise.resolve(1)
    .then(x => x + 1)
    .then(x => { throw new Error("стоп " + x); })
    .then(x => x * 100)
    .catch(e => e.message)
    .then(m => m + "!");
  console.log(value);
answer: "стоп 2!"
explain: |
  Исключение пропускает следующие `then` и попадает в `catch`. `catch` вернул строку, и цепочка продолжилась успешно.
```

```quiz
id: executor-sync
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const log = [];
  const p = new Promise(resolve => {
    log.push("исполнитель");
    resolve();
  });
  p.then(() => log.push("then"));
  log.push("после");
  await p;
  await null;
  console.log(log.join(" "));
answer: "исполнитель после then"
explain: |
  Функция, переданная в `new Promise`, выполняется сразу и синхронно. А колбэк `then` — всегда микрозадачей, даже если промис уже выполнен.
```

::::

::::part async и await

### async-функции

`async function` всегда возвращает **промис**: `return x` выполняет его значением `x`, `throw` — отклоняет. `await` приостанавливает функцию до выполнения промиса и возвращает его значение (или бросает его ошибку). Это сахар над `then`, как `async/await` в C#.

```javascript
async function loadDashboard(userId) {
  try {
    const user = await fetchUser(userId);
    const orders = await fetchOrders(user.id);
    return { user, orders };
  } catch (error) {
    showError(error);
    return null;
  } finally {
    hideSpinner();
  }
}
```

Пока функция ждёт `await`, поток свободен: выполняются другие задачи. Код после `await` выполняется микрозадачей.

### Последовательно или параллельно

```javascript
// Последовательно: 2 запроса по 1 с — 2 с
const user = await fetchUser(1);
const news = await fetchNews();

// Параллельно: оба запроса стартуют сразу — 1 с
const [user2, news2] = await Promise.all([fetchUser(1), fetchNews()]);
```

Если запросы независимы, их запускают одновременно. Последовательный `await` нужен, только когда второй запрос зависит от результата первого.

### await в цикле

```javascript
for (const id of ids) {
  await save(id);                            // по одному, по очереди
}
await Promise.all(ids.map(id => save(id)));  // все сразу
ids.forEach(async id => await save(id));     // ловушка: forEach не ждёт, ошибки потеряются
```

`forEach` не умеет ждать async-колбэки: функция идёт дальше сразу, а ошибки внутри никто не поймает. Используют `for...of` (по очереди) или `Promise.all` с `map` (параллельно).

### Отмена

У промиса нет встроенной отмены. Для этого есть `AbortController` (аналог `CancellationToken`):

```javascript
const controller = new AbortController();
fetch("/api/search?q=кот", { signal: controller.signal });
controller.abort();  // запрос прервётся, fetch отклонится с AbortError
```

:::level middle

### Гонки ответов

Пользователь быстро печатает в поиске: запросы «к», «ко», «кот» уходят один за другим, а ответы могут прийти в любом порядке. Если ответ на «к» придёт последним, на экране окажутся неверные результаты. Решения: отменять предыдущий запрос через `AbortController` или игнорировать ответы, которые пришли не на последний запрос (сравнивать номер запроса).

### Ограничение параллельности

`Promise.all` над тысячей адресов откроет тысячу запросов одновременно: сервер ответит ошибками, браузер упрётся в лимиты. Ограничение параллельности — пул из N «рабочих», каждый берёт следующую задачу, когда закончил свою.

```quiz
id: stale-response
type: choice
prompt: Поиск отправляет запрос на каждую букву, и иногда на экране остаются результаты для старого запроса. Почему?
options:
  - "Ответы приходят не в том порядке, в котором ушли запросы; старый ответ перезаписывает новый"
  - "Браузер кэширует запросы"
  - "await не дожидается ответа"
  - "fetch выполняет запросы по очереди"
answer: 0
explain: |
  Отменяйте устаревшие запросы через `AbortController` или проверяйте, что ответ относится к последнему запросу.
```

:::

```quiz
id: async-returns
type: output
lang: javascript
prompt: Что выведет код?
code: |
  async function getNumber() {
    return 42;
  }
  const result = getNumber();
  console.log(result instanceof Promise, await result);
answer: "true 42"
explain: |
  `async`-функция всегда возвращает промис, даже если внутри `return` обычного значения.
variants:
  - code: |
      async function fail() {
        throw new Error("упало");
      }
      try {
        await fail();
      } catch (e) {
        console.log("поймано:", e.message);
      }
    answer: "поймано: упало"
    explain: |
      Исключение в `async`-функции отклоняет её промис, а `await` превращает отклонение обратно в исключение, которое ловит `try/catch`.
```

```quiz
id: await-sequential
type: choice
prompt: "Два независимых запроса по 1 секунде написаны так: const a = await getA(); const b = await getB(); Сколько это займёт и как ускорить?"
options:
  - "Около 2 секунд; запустить одновременно: const [a, b] = await Promise.all([getA(), getB()])"
  - "Около 1 секунды, они и так параллельны"
  - "Около 2 секунд, ускорить нельзя"
  - "Около 1 секунды, если убрать await"
answer: 0
explain: |
  `await` ждёт первый запрос, прежде чем начать второй. Независимые запросы запускают вместе.
variants:
  - prompt: Почему ids.forEach(async id => await save(id)) — плохой способ сохранить все записи?
    options:
      - "forEach не ждёт async-колбэки: код идёт дальше до завершения сохранений, а их ошибки никто не поймает"
      - "forEach нельзя использовать с массивами id"
      - "save вызовется дважды"
      - "Это синтаксическая ошибка"
    explain: |
      По очереди — `for...of` с `await`, параллельно — `await Promise.all(ids.map(save))`.
```

```quiz
id: await-order
type: output
lang: javascript
prompt: Что выведет код?
code: |
  const log = [];
  async function task() {
    log.push("2");
    await null;
    log.push("4");
  }
  log.push("1");
  const t = task();
  log.push("3");
  await t;
  console.log(log.join(""));
answer: "1234"
explain: |
  Async-функция выполняется синхронно до первого `await`, затем возвращает управление. Продолжение после `await` выполняется микрозадачей, когда синхронный код закончится.
```

::::

::::practice

```quiz
id: all-task
type: code
lang: javascript
prompt: |
  Напишите `promiseAll(items)` — свою версию `Promise.all`: принимает массив промисов и обычных значений, возвращает промис массива результатов **в порядке входа**; отклоняется с ошибкой первого отклонённого промиса; для пустого массива — `[]`. И `promiseAllSettled(items)` — массив `{ status: "fulfilled", value }` или `{ status: "rejected", reason }`, никогда не отклоняется. Встроенные `Promise.all`, `allSettled`, `race` и `any` не используйте.
starter: |
  function promiseAll(items) {
  }

  function promiseAllSettled(items) {
  }
tests: |
  const delay = (ms, value, fail = false) =>
    new Promise((resolve, reject) => setTimeout(() => (fail ? reject(new Error(value)) : resolve(value)), ms));

  assert.equal(await promiseAll([delay(30, "a"), delay(10, "b"), "c"]), ["a", "b", "c"]);
  assert.equal(clock.now(), 30);
  assert.equal(await promiseAll([]), []);
  await assert.rejects(promiseAll([delay(50, "медленно"), delay(10, "сломалось", true)]), /сломалось/);

  const settled = await promiseAllSettled([delay(5, 1), delay(1, "нет", true), 3]);
  assert.equal(settled.map(s => s.status), ["fulfilled", "rejected", "fulfilled"]);
  assert.equal([settled[0].value, settled[1].reason.message, settled[2].value], [1, "нет", 3]);
  assert.equal(await promiseAllSettled([]), []);
solution: |
  function promiseAll(items) {
    return new Promise((resolve, reject) => {
      const results = new Array(items.length);
      let left = items.length;
      if (left === 0) resolve(results);
      items.forEach((item, i) => {
        Promise.resolve(item).then(value => {
          results[i] = value;
          if (--left === 0) resolve(results);
        }, reject);
      });
    });
  }

  function promiseAllSettled(items) {
    return promiseAll(items.map(item =>
      Promise.resolve(item).then(
        value => ({ status: "fulfilled", value }),
        reason => ({ status: "rejected", reason }))));
  }
explain: |
  Результат кладётся по индексу, а не через `push`: промисы завершаются в любом порядке. Счётчик оставшихся показывает, когда готово всё. Повторный `reject` или `resolve` ничего не делает — промис меняет состояние один раз, поэтому первая ошибка и побеждает. `allSettled` получается из `all`, если каждую ошибку превратить в обычное значение.
variants:
  - prompt: |
      Напишите `withTimeout(promise, ms)` — промис с тем же результатом, но если `promise` не завершился за `ms` миллисекунд, он отклоняется с `Error("Timeout after <ms> ms")`. И `promiseAny(items)` — свой `Promise.any`: первый успешный результат; если отклонились все, отклонить с `AggregateError`, в `errors` которого ошибки в порядке входа. Встроенные `Promise.race` и `Promise.any` не используйте.
    starter: |
      function withTimeout(promise, ms) {
      }

      function promiseAny(items) {
      }
    tests: |
      const delay = (ms, value, fail = false) =>
        new Promise((resolve, reject) => setTimeout(() => (fail ? reject(new Error(value)) : resolve(value)), ms));

      assert.equal(await withTimeout(delay(50, "ok"), 100), "ok");
      await assert.rejects(withTimeout(delay(500, "поздно"), 100), "Timeout after 100 ms");
      await assert.rejects(withTimeout(delay(10, "ошибка", true), 100), /ошибка/);

      assert.equal(await promiseAny([delay(30, "a", true), delay(20, "b"), delay(10, "c", true)]), "b");
      const error = await assert.rejects(promiseAny([delay(20, "x", true), delay(10, "y", true)]), AggregateError);
      assert.equal(error.errors.map(e => e.message), ["x", "y"]);
    solution: |
      function withTimeout(promise, ms) {
        return new Promise((resolve, reject) => {
          const timer = setTimeout(() => reject(new Error(`Timeout after ${ms} ms`)), ms);
          promise.then(
            value => { clearTimeout(timer); resolve(value); },
            error => { clearTimeout(timer); reject(error); });
        });
      }

      function promiseAny(items) {
        return new Promise((resolve, reject) => {
          const errors = new Array(items.length);
          let left = items.length;
          if (left === 0) reject(new AggregateError([], "All promises were rejected"));
          items.forEach((item, i) => {
            Promise.resolve(item).then(resolve, error => {
              errors[i] = error;
              if (--left === 0) reject(new AggregateError(errors, "All promises were rejected"));
            });
          });
        });
      }
    explain: |
      Тайм-аут не отменяет исходную операцию — он лишь перестаёт её ждать; чтобы прервать сам запрос, нужен `AbortController`. Таймер очищается, когда исходный промис завершился, иначе он висел бы впустую. В `promiseAny` первый успех сразу выполняет промис, а ошибки копятся до последней.
```

```quiz
id: retry-task
type: code
lang: javascript
prompt: |
  Напишите `retry(fn, { attempts = 3, delayMs = 100, factor = 2 } = {})` — вызывать асинхронную `fn(attempt)` (номер попытки с 1), пока она не выполнится успешно; между попытками ждать `delayMs`, затем `delayMs × factor`, затем `delayMs × factor²` и так далее (экспоненциальная задержка). После последней неудачной попытки — отклонить с ошибкой последней попытки. Время виртуальное: ожидание через `setTimeout` проходит мгновенно, `clock.now()` показывает, сколько «прошло».
starter: |
  async function retry(fn, { attempts = 3, delayMs = 100, factor = 2 } = {}) {
  }
tests: |
  let calls = 0;
  const flaky = async attempt => {
    calls++;
    if (attempt < 3) throw new Error(`сбой ${attempt}`);
    return "данные";
  };
  assert.equal(await retry(flaky), "данные");
  assert.equal(calls, 3);
  assert.equal(clock.now(), 300);

  const start = clock.now();
  const error = await assert.rejects(retry(async a => { throw new Error(`нет ${a}`); }, { attempts: 4, delayMs: 50, factor: 3 }));
  assert.equal(error.message, "нет 4");
  assert.equal(clock.now() - start, 50 + 150 + 450);

  assert.equal(await retry(async () => "сразу"), "сразу");
solution: |
  const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

  async function retry(fn, { attempts = 3, delayMs = 100, factor = 2 } = {}) {
    let wait = delayMs;
    for (let attempt = 1; ; attempt++) {
      try {
        return await fn(attempt);
      } catch (error) {
        if (attempt >= attempts) throw error;
        await sleep(wait);
        wait *= factor;
      }
    }
  }
explain: |
  `return await` внутри `try` важен: без `await` отклонённый промис ушёл бы наружу мимо `catch`, и повтора не случилось бы. Растущая задержка даёт перегруженному серверу время восстановиться; в настоящем коде к ней добавляют случайный разброс, чтобы тысячи клиентов не повторяли запросы одновременно.
variants:
  - prompt: |
      Напишите `mapLimit(items, limit, fn)` — применить асинхронную `fn(item, index)` ко всем элементам, выполняя одновременно не больше `limit` вызовов; результат — массив в порядке входа. Как только один вызов завершился, начинается следующий. При ошибке любого вызова — отклонить с ней (новые вызовы не начинать). Время виртуальное.
    starter: |
      async function mapLimit(items, limit, fn) {
      }
    tests: |
      const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
      let active = 0;
      let peak = 0;
      const load = async (ms, i) => {
        active++;
        peak = Math.max(peak, active);
        await sleep(ms);
        active--;
        return `${i}:${ms}`;
      };
      const result = await mapLimit([30, 10, 20, 10, 40], 2, load);
      assert.equal(result, ["0:30", "1:10", "2:20", "3:10", "4:40"]);
      assert.equal(peak, 2);
      assert.equal(clock.now(), 70);
      assert.equal(await mapLimit([], 3, load), []);

      let started = 0;
      await assert.rejects(mapLimit([1, 2, 3, 4, 5, 6], 2, async x => {
        started++;
        await sleep(10);
        if (x === 2) throw new Error("плохой элемент");
        return x;
      }), /плохой элемент/);
      assert.ok(started < 6);
    solution: |
      async function mapLimit(items, limit, fn) {
        const results = new Array(items.length);
        let next = 0;
        let failed = false;

        async function worker() {
          while (next < items.length && !failed) {
            const index = next++;
            try {
              results[index] = await fn(items[index], index);
            } catch (error) {
              failed = true;
              throw error;
            }
          }
        }

        const workers = Array.from({ length: Math.min(limit, items.length) }, worker);
        await Promise.all(workers);
        return results;
      }
    explain: |
      `limit` «рабочих» берут задачи из общего счётчика: освободившийся сразу берёт следующую, поэтому одновременно выполняется не больше `limit` вызовов. Поток один, поэтому `next++` безопасен — между проверкой и увеличением никто не вклинится. Так ограничивают число параллельных загрузок, чтобы не положить сервер.
```

::::

::::traps

- **JavaScript однопоточный**: долгий синхронный код замораживает страницу.
- **Микрозадачи (промисы) раньше макрозадач (таймеров).**
- **`setTimeout(fn, 0)` — не «сразу»**, задержка минимальная, а не точная.
- **Исполнитель `new Promise` запускается синхронно**, колбэки `then` — асинхронно.
- **`Promise.all` возвращает результаты в порядке входа** и падает на первой ошибке.
- **`async`-функция всегда возвращает промис.**
- **Последовательный `await` независимых запросов — медленно**: `Promise.all`.
- **`forEach` не ждёт async-колбэки.**
- **`return promise` в `try` без `await` — ошибка мимо `catch`.**
- **Отклонённый промис без `catch` — потерянная ошибка.**

::::

::::summary

```quiz
id: async-recall
type: recall
prompt: Что нужно знать об асинхронности в JavaScript?
answer: |
  **Event loop:** один поток; стек вызовов → все микрозадачи (then, await, queueMicrotask) → отрисовка → одна макрозадача (таймер, событие, сеть); setTimeout(0) после текущего кода и микрозадач; задержка минимальная; тяжёлое — в Web Worker.
  **Промисы:** pending → fulfilled/rejected один раз; исполнитель синхронный; then возвращает новый промис, распрямляет вложенные; ошибки летят до catch; finally; all (порядок входа, первая ошибка), allSettled, race (тайм-аут), any; обрабатывать отклонения.
  **async/await:** async всегда возвращает промис; await приостанавливает функцию, поток свободен; try/catch/finally; независимые запросы — Promise.all; в цикле — for...of или Promise.all(map), не forEach; return await в try; AbortController для отмены.
  **Middle:** гонки ответов (отмена или проверка последнего запроса), ограничение параллельности пулом рабочих.
```

::::

::::test

```quiz
id: test-single-thread
type: choice
part: "Event loop"
prompt: Если JavaScript однопоточный, как он не зависает при ожидании ответа сервера?
options:
  - "Ожидание сети выполняет браузер, а колбэк ставится в очередь и выполняется, когда поток свободен"
  - "Каждый запрос получает свой поток JavaScript"
  - "Браузер останавливает код до ответа"
  - "JavaScript на самом деле многопоточный"
answer: 0
explain: |
  Код не ждёт, а подписывается на результат.
```

```quiz
id: test-micro-macro
type: output
lang: javascript
part: "Event loop"
prompt: Что выведет код?
code: |
  const log = [];
  setTimeout(() => log.push("t1"), 0);
  setTimeout(() => {
    log.push("t2");
    Promise.resolve().then(() => log.push("p2"));
  }, 0);
  setTimeout(() => log.push("t3"), 0);
  Promise.resolve().then(() => log.push("p1"));
  setTimeout(() => console.log(log.join(" ")), 10);
answer: "p1 t1 t2 p2 t3"
explain: |
  После каждой макрозадачи выполняются все микрозадачи: `p2` успевает раньше `t3`.
```

```quiz
id: test-worker
type: choice
part: "Event loop"
prompt: Что такое Web Worker?
options:
  - "Отдельный поток для JavaScript без доступа к DOM; общается со страницей сообщениями"
  - "Сервер для фоновых задач"
  - "Функция для таймеров"
  - "Расширение браузера"
answer: 0
explain: |
  В воркер выносят тяжёлые вычисления, чтобы интерфейс не зависал.
```

```quiz
id: test-promise-once
type: output
lang: javascript
part: "Промисы"
prompt: Что выведет код?
code: |
  const p = new Promise((resolve, reject) => {
    resolve("первый");
    resolve("второй");
    reject(new Error("ошибка"));
  });
  console.log(await p);
answer: "первый"
explain: |
  Промис меняет состояние только один раз; последующие `resolve` и `reject` игнорируются.
```

```quiz
id: test-then-value
type: output
lang: javascript
part: "Промисы"
prompt: Что выведет код?
code: |
  const result = await Promise.resolve(5)
    .then(x => Promise.resolve(x * 2))
    .then(x => x + 1);
  console.log(result);
answer: "11"
explain: |
  Если колбэк `then` возвращает промис, следующий `then` получает его значение, а не сам промис.
```

```quiz
id: test-all-fail
type: output
lang: javascript
part: "Промисы"
prompt: Что выведет код?
code: |
  try {
    await Promise.all([Promise.resolve(1), Promise.reject(new Error("упал второй")), Promise.resolve(3)]);
    console.log("успех");
  } catch (e) {
    console.log(e.message);
  }
answer: "упал второй"
explain: |
  `Promise.all` отклоняется при первой ошибке, остальные результаты теряются.
```

```quiz
id: test-finally
type: output
lang: javascript
part: "Промисы"
prompt: Что выведет код?
code: |
  const log = [];
  await Promise.reject(new Error("x"))
    .finally(() => log.push("finally"))
    .catch(() => log.push("catch"));
  console.log(log.join(" "));
answer: "finally catch"
explain: |
  `finally` выполняется при любом исходе и передаёт результат (здесь ошибку) дальше по цепочке.
```

```quiz
id: test-await-value
type: output
lang: javascript
part: "async и await"
prompt: Что выведет код?
code: |
  const x = await 5;
  console.log(x + 1);
answer: "6"
explain: |
  `await` обычного значения просто возвращает его (после микрозадачи).
```

```quiz
id: test-return-await
type: output
lang: javascript
part: "async и await"
prompt: Что выведет код?
code: |
  const failing = async () => { throw new Error("сбой"); };
  async function a() {
    try { return failing(); } catch { return "поймано"; }
  }
  async function b() {
    try { return await failing(); } catch { return "поймано"; }
  }
  const ra = await a().catch(e => e.message);
  const rb = await b();
  console.log(ra, rb);
answer: "сбой поймано"
explain: |
  В `a` промис возвращается без ожидания, и его отклонение происходит уже после выхода из `try`. В `b` `await` превращает отклонение в исключение внутри `try`.
```

```quiz
id: test-abort
type: choice
part: "async и await"
prompt: Как отменить запрос fetch, если пользователь ушёл со страницы?
options:
  - "Передать signal из AbortController и вызвать controller.abort()"
  - "Вызвать promise.cancel()"
  - "Присвоить промису null"
  - "Запросы отменить нельзя"
answer: 0
explain: |
  После `abort()` `fetch` отклоняется с ошибкой `AbortError`.
```

```quiz
id: test-parallel-time
type: output
lang: javascript
part: "async и await"
prompt: "Функция sleep(ms) ждёт ms миллисекунд. Что выведет код (время округлено до сотен)?"
code: |
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const start = Date.now();
  await Promise.all([sleep(200), sleep(300)]);
  await sleep(100);
  console.log(Math.round((Date.now() - start) / 100) * 100);
answer: "400"
explain: |
  Параллельные ожидания длятся столько, сколько самое долгое (300 мс), потом ещё 100 мс последовательно.
```

```quiz
id: test-request-id
type: choice
part: "async и await"
level: middle
prompt: Как без отмены запросов не показать устаревшие результаты поиска?
options:
  - "Увеличивать номер запроса при каждом вводе и применять ответ, только если его номер совпадает с последним"
  - "Ставить await перед каждым запросом"
  - "Использовать Promise.all"
  - "Добавить setTimeout(0)"
answer: 0
explain: |
  Ответы на старые запросы просто игнорируются.
```

```quiz
id: test-limit
type: choice
part: "async и await"
level: middle
prompt: Почему Promise.all(urls.map(fetch)) для 5000 адресов — плохая идея?
options:
  - "Все 5000 запросов стартуют одновременно: сервер и браузер не справятся; нужна ограниченная параллельность"
  - "Promise.all не принимает больше 1000 промисов"
  - "fetch нельзя передавать в map"
  - "Результаты придут в случайном порядке"
answer: 0
explain: |
  Пул из нескольких рабочих выполняет запросы порциями.
```

::::
