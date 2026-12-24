---
id: fe.js.browser
title: DOM, события, fetch и CORS
level: junior
tracks: [frontend, fullstack]
minutes: 50
order: 5
requires: [fe.js.async]
quickCheck: [bubbling, delegation, fetch-404, cors-who]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-fetch-404
type: choice
prompt: Код делает try { const r = await fetch("/api/user/999"); const user = await r.json(); } catch { showError(); }. Сервер отвечает 404 с телом-объектом ошибки. Покажется ли ошибка?
options:
  - "Нет: fetch не отклоняется на 404, а r.json() разберёт тело ошибки как данные пользователя"
  - "Да, fetch бросит исключение на любой код, кроме 200"
  - "Да, r.json() упадёт"
  - "Браузер покажет свою страницу 404"
answer: 0
explain: |
  `fetch` отклоняется только при сетевой ошибке. Статус ответа нужно проверять самому: `if (!r.ok) ...`.
```

::::

::::part DOM

### Поиск элементов

DOM — дерево объектов страницы. Корень — `document`.

```javascript
document.querySelector(".cart .total");  // первый подходящий под CSS-селектор, или null
document.querySelectorAll("li.item");    // все подходящие: NodeList (forEach есть, map — нет)
document.getElementById("main");
element.closest(".card");                // ближайший предок (или сам элемент), подходящий под селектор
element.matches(".active");              // подходит ли элемент под селектор
```

`querySelectorAll` возвращает **статичный** список на момент вызова: элементы, добавленные позже, в нём не появятся.

### Изменение

```javascript
const item = document.createElement("li");
item.textContent = name;            // текст — безопасно
item.classList.add("item", "new");  // классы: add, remove, toggle, contains
item.dataset.id = "42";             // атрибут data-id="42"
item.setAttribute("aria-selected", "true");
list.append(item);                  // добавить в конец; prepend, before, after
item.remove();
```

- `textContent` — текст без разметки; `innerHTML` — разбор HTML (опасно с данными пользователя: XSS).
- `classList` удобнее, чем строка `className`.
- `style.color = "red"` задаёт инлайн-стиль; чаще правильнее переключать класс.
- Атрибут (`getAttribute("value")`) — исходное значение из HTML, свойство (`input.value`) — текущее состояние.

### Производительность

Каждое изменение DOM может вызвать пересчёт раскладки. При добавлении многих элементов собирают их в `DocumentFragment` или строят массив и вставляют одним вызовом `append(...items)`. Фреймворки (React, Vue, Angular) берут эту работу на себя: вы описываете, **что** должно быть на экране, а они вычисляют минимальные изменения DOM.

```quiz
id: query-null
type: choice
prompt: Что вернёт document.querySelector(".missing"), если такого элемента нет?
options:
  - "null — поэтому вызов метода у результата без проверки упадёт с TypeError"
  - "Пустой массив"
  - "undefined"
  - "Бросит исключение сразу"
answer: 0
explain: |
  `querySelectorAll` в том же случае вернёт пустой `NodeList`.
variants:
  - prompt: Чем element.closest(".card") отличается от element.querySelector(".card")?
    options:
      - "closest ищет вверх по предкам (начиная с самого элемента), querySelector — вниз среди потомков"
      - "Ничем"
      - "closest ищет только среди соседей"
      - "querySelector ищет по всему документу"
    explain: |
      `closest` незаменим при делегировании событий: от элемента, по которому кликнули, найти нужный контейнер.
```

```quiz
id: attr-vs-prop
type: choice
prompt: В HTML поле <input value="Аня">. Пользователь стёр и ввёл «Боб». Что вернут input.value и input.getAttribute("value")?
options:
  - "\"Боб\" и \"Аня\": свойство — текущее состояние, атрибут — исходное значение из разметки"
  - "Оба \"Боб\""
  - "Оба \"Аня\""
  - "\"Аня\" и \"Боб\""
answer: 0
explain: |
  Свойства DOM-объекта и атрибуты HTML связаны, но это не одно и то же.
```

::::

::::part События

### Подписка

```javascript
button.addEventListener("click", event => {
  event.target;                                // элемент, на котором событие возникло
  event.currentTarget;                         // элемент, чей обработчик сейчас выполняется
  event.preventDefault();                      // отменить действие браузера (переход по ссылке, отправку формы)
});
button.removeEventListener("click", handler);  // нужна та же самая функция
```

Частые события: `click`, `input` (каждое изменение поля), `change` (после завершения изменения), `submit` (у формы), `keydown`, `focus`/`blur`, `DOMContentLoaded`, `scroll`.

Отправку формы обрабатывают через `submit` у **формы**, а не `click` у кнопки: так работает и Enter в поле.

### Всплытие и погружение

Событие проходит три фазы:

1. **Погружение** (capturing): от `window` вниз до цели. Слушают его обработчики с `{ capture: true }`.
2. **Цель**: обработчики на самом элементе.
3. **Всплытие** (bubbling): от цели обратно вверх, через всех предков. По умолчанию обработчики работают здесь.

Клик по `<span>` внутри `<button>` внутри `<li>` вызовет обработчики `click` у `span`, потом у `button`, потом у `li` и выше.

- `event.stopPropagation()` — прекратить дальнейшее распространение;
- `event.preventDefault()` — отменить действие браузера, распространение при этом продолжается. Это **разные вещи**.

Некоторые события не всплывают: `focus`, `blur` (вместо них всплывающие `focusin`, `focusout`).

### Делегирование

Вместо обработчика на каждой из тысячи строк — **один на общем контейнере**:

```javascript
list.addEventListener("click", event => {
  const button = event.target.closest("button.delete");
  if (!button || !list.contains(button)) return;
  removeItem(button.closest("li").dataset.id);
});
```

Плюсы: меньше обработчиков, работает для элементов, добавленных **после** подписки. `closest` нужен, потому что `target` может оказаться вложенным элементом — иконкой внутри кнопки.

```quiz
id: bubbling
type: choice
prompt: Обработчики click стоят на ul и на button внутри li. Пользователь кликнул по иконке svg внутри button. В каком порядке они сработают?
options:
  - "Сначала у button, потом у ul: событие всплывает от цели вверх"
  - "Сначала у ul, потом у button"
  - "Только у button"
  - "Только у ul"
answer: 0
explain: |
  По умолчанию обработчики работают на фазе всплытия: от цели к корню. Порядок «сверху вниз» был бы при `capture: true`.
variants:
  - prompt: Чем stopPropagation() отличается от preventDefault()?
    options:
      - "stopPropagation останавливает распространение события по дереву, preventDefault отменяет действие браузера по умолчанию"
      - "Это синонимы"
      - "preventDefault останавливает всплытие"
      - "stopPropagation отменяет переход по ссылке"
    explain: |
      Ссылка с `stopPropagation` всё равно перейдёт, а с `preventDefault` — событие всё равно всплывёт.
```

```quiz
id: delegation
type: choice
prompt: В список задач элементы добавляются динамически, у каждого есть кнопка «удалить». Как обработать клики лучше всего?
options:
  - "Один обработчик на списке: event.target.closest(\"button.delete\") находит кнопку, работает и для новых элементов"
  - "Добавлять обработчик каждой кнопке при создании и никогда не снимать"
  - "Опрашивать список таймером"
  - "Атрибут onclick в HTML строкой"
answer: 0
explain: |
  Делегирование использует всплытие: клик по любой кнопке дойдёт до списка.
```

```quiz
id: submit-not-click
type: choice
prompt: Почему отправку формы обрабатывают событием submit на форме, а не click на кнопке?
options:
  - "submit срабатывает и по Enter в поле, и по кнопке; click по кнопке не ловит Enter"
  - "click не работает на кнопках"
  - "submit быстрее"
  - "Это одно и то же"
answer: 0
explain: |
  В обработчике `submit` вызывают `event.preventDefault()`, чтобы страница не перезагрузилась.
```

::::

::::part Сеть и хранилища

### fetch

```javascript
async function loadUser(id) {
  const response = await fetch(`/api/users/${id}`, {
    headers: { Accept: "application/json" },
  });
  if (!response.ok) throw new Error(`HTTP ${response.status}`);  // fetch не бросает на 404 и 500
  return await response.json();
}

await fetch("/api/orders", {
  method: "POST",
  headers: { "Content-Type": "application/json" },
  body: JSON.stringify({ productId: 7, qty: 1 }),
});
```

- `fetch` отклоняется **только при сетевой ошибке** (нет связи, CORS, отмена). Коды 4xx и 5xx — обычный ответ: проверяйте `response.ok` (статус 200–299) или `response.status`.
- Тело читается **один раз**: `json()`, `text()` или `blob()`.
- Куки на другой домен по умолчанию не отправляются: нужен `credentials: "include"`.

### CORS

Браузер применяет **политику одного источника** (same-origin policy): скрипт со страницы `https://shop.ru` не может прочитать ответ с `https://api.shop.ru` — это другой **источник** (origin = схема + домен + порт).

**CORS** (Cross-Origin Resource Sharing) — способ, которым **сервер** разрешает другим источникам читать свои ответы: заголовком `Access-Control-Allow-Origin: https://shop.ru`.

Для «непростых» запросов (метод `PUT`/`DELETE`, заголовок `Content-Type: application/json`, свои заголовки) браузер сначала отправляет **предварительный запрос** `OPTIONS` (preflight) и спрашивает разрешения; только если сервер ответил согласием, уходит основной запрос.

Важно понимать:

- CORS настраивается **на сервере** (в ASP.NET Core — `AddCors`/`UseCors`), с фронтенда его «починить» нельзя;
- CORS — защита **пользователя в браузере**, а не сервера: curl и Postman его не соблюдают;
- `Access-Control-Allow-Origin: *` нельзя совмещать с отправкой кук (`credentials`).

### Хранилища

| | Объём | Живёт | Уходит на сервер |
|---|---|---|---|
| `localStorage` | ~5 МБ | пока не удалят | нет |
| `sessionStorage` | ~5 МБ | до закрытия вкладки | нет |
| куки | ~4 КБ | до срока `Expires`/`Max-Age` | **с каждым запросом** на свой домен |
| IndexedDB | много | пока не удалят | нет |

- `localStorage` хранит **только строки**: объекты — через `JSON.stringify`/`JSON.parse`. Доступ синхронный.
- Токены в `localStorage` доступны любому скрипту на странице — при XSS их украдут. Для сессии надёжнее кука с `HttpOnly`, `Secure` и `SameSite`.
- `SameSite=Lax`/`Strict` у куки защищает от **CSRF** — подделки запроса с чужого сайта.

:::level middle

### Как браузер делает предварительный запрос

Простой запрос — методы `GET`, `HEAD`, `POST` с «безопасными» заголовками и `Content-Type` из `text/plain`, `multipart/form-data`, `application/x-www-form-urlencoded`. Всё остальное требует preflight: `OPTIONS` с заголовками `Access-Control-Request-Method` и `Access-Control-Request-Headers`; сервер отвечает `Access-Control-Allow-Methods`, `Access-Control-Allow-Headers` и `Access-Control-Max-Age` (сколько кэшировать разрешение).

Важная деталь: простой запрос **уходит на сервер и выполняется** даже без разрешения — браузер лишь не отдаёт ответ скрипту. Поэтому изменяющие действия не должны полагаться на CORS как на защиту: от CSRF защищают `SameSite`-куки и анти-CSRF-токены.

```quiz
id: simple-request-executes
type: choice
prompt: Сайт злоумышленника отправляет простой POST-запрос формы на ваш API, где CORS для чужих источников не настроен. Что произойдёт?
options:
  - "Запрос дойдёт до сервера и выполнится; браузер только не даст скрипту прочитать ответ"
  - "Браузер не отправит запрос вовсе"
  - "Сервер автоматически отклонит запрос"
  - "Браузер отправит только OPTIONS"
answer: 0
explain: |
  Поэтому от CSRF защищаются отдельно: `SameSite`-куки, анти-CSRF-токены, проверка `Origin`.
```

:::

```quiz
id: fetch-404
type: output
lang: javascript
prompt: "Функция fakeFetch ведёт себя как fetch и для этого адреса отвечает статусом 404. Что выведет код?"
code: |
  const fakeFetch = async () => ({ ok: false, status: 404, json: async () => ({ error: "not found" }) });
  try {
    const response = await fakeFetch("/api/users/999");
    console.log("ответ", response.status, response.ok);
  } catch {
    console.log("исключение");
  }
answer: "ответ 404 false"
explain: |
  `fetch` выполняет промис и для 404, и для 500 — исключения нет. Статус проверяют вручную через `ok` или `status`.
variants:
  - prompt: "Функция fakeFetch ведёт себя как fetch, когда сеть недоступна. Что выведет код?"
    code: |
      const fakeFetch = async () => { throw new TypeError("Failed to fetch"); };
      try {
        const response = await fakeFetch("/api/users/1");
        console.log("ответ", response.status);
      } catch (e) {
        console.log("исключение", e.name);
      }
    answer: "исключение TypeError"
    explain: |
      Отклоняется `fetch` только при сетевой ошибке: нет связи, отказ CORS, отмена запроса.
```

```quiz
id: cors-who
type: choice
prompt: Фронтенд на http://localhost:5173 получает ошибку CORS при запросе к API на http://localhost:5000. Где это исправляют?
options:
  - "На сервере API: разрешить источник http://localhost:5173 в политике CORS"
  - "Во фронтенде: добавить заголовок Access-Control-Allow-Origin в запрос"
  - "В настройках браузера пользователя"
  - "Поменять fetch на XMLHttpRequest"
answer: 0
explain: |
  Разрешение выдаёт сервер заголовками ответа. Разный порт — уже другой источник.
variants:
  - prompt: Какие адреса относятся к тому же источнику (origin), что https://shop.ru/catalog?
    options:
      - "https://shop.ru/cart"
      - "http://shop.ru/catalog"
      - "https://api.shop.ru/catalog"
      - "https://shop.ru:8443/catalog"
    explain: |
      Источник — схема, домен и порт целиком. Другой путь не важен, а другая схема, поддомен или порт — уже другой источник.
```

```quiz
id: storage-strings
type: output
lang: javascript
prompt: "Объект storage ведёт себя как localStorage: хранит только строки. Что выведет код?"
code: |
  const data = {};
  const storage = { setItem: (k, v) => (data[k] = String(v)), getItem: k => data[k] ?? null };
  storage.setItem("cart", { items: 3 });
  storage.setItem("count", 5);
  console.log(storage.getItem("cart"), typeof storage.getItem("count"));
answer: "[object Object] string"
explain: |
  Значение приводится к строке: объект превращается в бесполезное `[object Object]`. Объекты сохраняют через `JSON.stringify` и читают через `JSON.parse`.
```

::::

::::practice

```quiz
id: propagation-task
type: code
lang: javascript
prompt: |
  Смоделируйте распространение события. `path` — имена элементов от корня до цели (`["window", "ul", "li", "button"]`). Обработчик: `{ node, capture = false, name, stop = false }`. `dispatch(path, listeners)` возвращает имена вызванных обработчиков по порядку: фаза погружения — от корня к родителю цели, обработчики с `capture: true`; фаза цели — обработчики цели в порядке регистрации, независимо от `capture`; фаза всплытия — от родителя цели к корню, обработчики без `capture`. На одном элементе и в одной фазе — в порядке регистрации. Если вызванный обработчик имеет `stop: true`, остальные обработчики этого же элемента в этой фазе ещё выполняются, но дальше событие не идёт.
starter: |
  function dispatch(path, listeners) {
  }
tests: |
  const path = ["window", "ul", "li", "button"];
  assert.equal(dispatch(path, [
    { node: "ul", name: "ul-bubble" },
    { node: "button", name: "button" },
    { node: "window", name: "win-capture", capture: true },
    { node: "li", name: "li-bubble" },
    { node: "ul", name: "ul-capture", capture: true },
  ]), ["win-capture", "ul-capture", "button", "li-bubble", "ul-bubble"]);

  assert.equal(dispatch(path, [
    { node: "ul", name: "ul" },
    { node: "li", name: "li-stop", stop: true },
    { node: "li", name: "li-second" },
  ]), ["li-stop", "li-second"]);

  assert.equal(dispatch(path, [
    { node: "window", name: "w", capture: true, stop: true },
    { node: "button", name: "b" },
  ]), ["w"]);

  assert.equal(dispatch(path, [
    { node: "button", name: "t1", capture: false },
    { node: "button", name: "t2", capture: true },
  ]), ["t1", "t2"]);
solution: |
  function dispatch(path, listeners) {
    const calls = [];
    const target = path.length - 1;
    const phases = [];
    for (let i = 0; i < target; i++) phases.push({ node: path[i], fits: l => l.capture });
    phases.push({ node: path[target], fits: () => true });
    for (let i = target - 1; i >= 0; i--) phases.push({ node: path[i], fits: l => !l.capture });

    for (const phase of phases) {
      let stopped = false;
      for (const listener of listeners) {
        if (listener.node !== phase.node || !phase.fits(listener)) continue;
        calls.push(listener.name);
        if (listener.stop) stopped = true;
      }
      if (stopped) break;
    }
    return calls;
  }
explain: |
  Порядок — вниз по погружению, цель, вверх по всплытию. `stopPropagation` не мешает другим обработчикам того же элемента; чтобы остановить и их, есть `stopImmediatePropagation`. Обработчик с `capture` на `window` может перехватить любое событие страницы раньше всех — так работают, например, глобальные горячие клавиши.
variants:
  - prompt: |
      Смоделируйте делегирование. Элемент: `{ tag, id, classes: [] }`. `path` — массив элементов от цели к корню (`[svg, button, li, ul, body]`). `matches(element, selector)` — простой селектор из тега, `#id` и классов без пробелов (`button`, `.delete`, `button.delete.small`, `li#item-3`). `closest(path, selector, container)` — первый элемент пути (начиная с цели), подходящий под селектор, но только до элемента-контейнера включительно (сравнение по ссылке); если контейнер встретился раньше совпадения или совпадений нет — `null`.
    starter: |
      function matches(element, selector) {
      }

      function closest(path, selector, container) {
      }
    tests: |
      const ul = { tag: "ul", id: "list", classes: ["todo"] };
      const li = { tag: "li", id: "item-3", classes: ["item", "done"] };
      const button = { tag: "button", id: "", classes: ["delete", "small"] };
      const svg = { tag: "svg", id: "", classes: ["icon"] };
      const body = { tag: "body", id: "", classes: ["delete"] };
      const path = [svg, button, li, ul, body];

      assert.ok(matches(button, "button.delete.small"));
      assert.ok(matches(li, "li#item-3.done"));
      assert.notOk(matches(button, "button.large"));
      assert.notOk(matches(li, "#item-4"));
      assert.ok(closest(path, ".delete", ul) === button);
      assert.ok(closest(path, "li", ul) === li);
      assert.equal(closest(path, ".delete", li), button);
      assert.equal(closest([li, ul, body], ".delete", ul), null);
      assert.equal(closest(path, "form", ul), null);
    solution: |
      function matches(element, selector) {
        const tokens = selector.match(/[#.]?[\w-]+/g) || [];
        return tokens.every(token => {
          if (token.startsWith("#")) return element.id === token.slice(1);
          if (token.startsWith(".")) return element.classes.includes(token.slice(1));
          return element.tag === token.toLowerCase();
        });
      }

      function closest(path, selector, container) {
        for (const element of path) {
          if (matches(element, selector)) return element;
          if (element === container) return null;
        }
        return null;
      }
    explain: |
      Ограничение контейнером важно: у `body` тоже есть класс `delete`, и без проверки клик мимо кнопки внутри списка «нашёл» бы `body`. В браузере это `event.target.closest(selector)` плюс `list.contains(found)`. Иконка внутри кнопки — типичная причина, почему проверка `event.target.matches(".delete")` иногда не срабатывает.
```

```quiz
id: fetch-task
type: code
lang: javascript
prompt: |
  Напишите `createApi(fetchFn, baseUrl)` — обёртку над `fetch` (передаётся аргументом, чтобы тесты могли подменить сеть). Метод `request(method, path, body)` отправляет `fetchFn(baseUrl + path, { method, headers, body })`; если `body` передан, он сериализуется в JSON, а в `headers` добавляется `"Content-Type": "application/json"`; `Accept: "application/json"` — всегда. При `response.ok` — вернуть `await response.json()` (для статуса 204 — `null`). Иначе бросить `HttpError` со свойствами `status` и `body` (результат `response.json()`, или `null`, если он бросил), сообщение — `"HTTP <status>"`. Сетевая ошибка пробрасывается как есть. Методы `get(path)` и `post(path, body)` — сокращения. Класс `HttpError` наследует `Error`.
starter: |
  class HttpError extends Error {
  }

  function createApi(fetchFn, baseUrl) {
  }
tests: |
  const calls = [];
  const fakeFetch = async (url, options) => {
    calls.push({ url, ...options });
    if (url.endsWith("/users/1")) return { ok: true, status: 200, json: async () => ({ id: 1, name: "Аня" }) };
    if (url.endsWith("/orders")) return { ok: true, status: 201, json: async () => ({ id: 7, ...JSON.parse(options.body) }) };
    if (url.endsWith("/logout")) return { ok: true, status: 204, json: async () => { throw new SyntaxError("пусто"); } };
    if (url.endsWith("/broken")) return { ok: false, status: 500, json: async () => { throw new SyntaxError("не JSON"); } };
    if (url.endsWith("/offline")) throw new TypeError("Failed to fetch");
    return { ok: false, status: 404, json: async () => ({ error: "not found" }) };
  };
  const api = createApi(fakeFetch, "https://api.shop.ru");

  assert.equal(await api.get("/users/1"), { id: 1, name: "Аня" });
  assert.equal(calls[0], { url: "https://api.shop.ru/users/1", method: "GET", headers: { Accept: "application/json" }, body: undefined });

  assert.equal(await api.post("/orders", { productId: 3 }), { id: 7, productId: 3 });
  assert.equal(calls[1].headers, { Accept: "application/json", "Content-Type": "application/json" });
  assert.equal(calls[1].body, '{"productId":3}');

  assert.equal(await api.request("POST", "/logout"), null);

  const notFound = await assert.rejects(api.get("/users/999"), HttpError);
  assert.equal([notFound.status, notFound.body, notFound.message, notFound instanceof Error], [404, { error: "not found" }, "HTTP 404", true]);
  const broken = await assert.rejects(api.get("/broken"), HttpError);
  assert.equal([broken.status, broken.body], [500, null]);
  await assert.rejects(api.get("/offline"), TypeError);
solution: |
  class HttpError extends Error {
    constructor(status, body) {
      super(`HTTP ${status}`);
      this.name = "HttpError";
      this.status = status;
      this.body = body;
    }
  }

  function createApi(fetchFn, baseUrl) {
    async function request(method, path, body) {
      const headers = { Accept: "application/json" };
      if (body !== undefined) headers["Content-Type"] = "application/json";
      const response = await fetchFn(baseUrl + path, {
        method,
        headers,
        body: body === undefined ? undefined : JSON.stringify(body),
      });

      if (!response.ok) {
        let errorBody = null;
        try {
          errorBody = await response.json();
        } catch {
          errorBody = null;
        }
        throw new HttpError(response.status, errorBody);
      }
      return response.status === 204 ? null : await response.json();
    }

    return {
      request,
      get: path => request("GET", path),
      post: (path, body) => request("POST", path, body),
    };
  }
explain: |
  Главное — проверка `response.ok`: без неё ответ 404 с телом ошибки тихо превратился бы в «данные». Тело ошибки сохраняется, чтобы показать пользователю сообщение сервера (например, `ProblemDetails` из ASP.NET Core). Своя ошибка с кодом позволяет вызывающему коду различать «не найдено», «нет прав» и «упала сеть». Передача `fetch` аргументом — внедрение зависимости, как в C#: так обёртку легко тестировать.
variants:
  - prompt: |
      Напишите `corsCheck(request, policy)` — решение браузера и сервера по CORS. `request`: `{ origin, method, headers: [] }` — имена заголовков, которые добавил скрипт. `policy`: `{ origins: [] (или ["*"]), methods: [], headers: [], credentials }`. Запрос простой, если метод `GET`, `HEAD` или `POST`, а все заголовки из списка `accept`, `accept-language`, `content-language`, `content-type` (имена без учёта регистра); иначе нужен preflight. Разрешено, если источник есть в `origins` (или там `"*"` и `credentials` не `true`), а для preflight-запроса ещё и метод есть в `methods`, и каждый заголовок есть в `headers` (без учёта регистра). Вернуть `{ preflight, allowed }`. Для простоты: `content-type` всегда считается безопасным.
    starter: |
      function corsCheck(request, policy) {
      }
    tests: |
      const policy = { origins: ["https://shop.ru"], methods: ["GET", "POST", "PUT"], headers: ["Content-Type", "Authorization"], credentials: true };
      assert.equal(corsCheck({ origin: "https://shop.ru", method: "GET", headers: [] }, policy), { preflight: false, allowed: true });
      assert.equal(corsCheck({ origin: "https://evil.ru", method: "GET", headers: [] }, policy), { preflight: false, allowed: false });
      assert.equal(corsCheck({ origin: "https://shop.ru", method: "PUT", headers: ["authorization"] }, policy), { preflight: true, allowed: true });
      assert.equal(corsCheck({ origin: "https://shop.ru", method: "DELETE", headers: [] }, policy), { preflight: true, allowed: false });
      assert.equal(corsCheck({ origin: "https://shop.ru", method: "POST", headers: ["X-Trace-Id"] }, policy), { preflight: true, allowed: false });
      const open = { origins: ["*"], methods: ["GET"], headers: [], credentials: false };
      assert.equal(corsCheck({ origin: "https://any.site", method: "GET", headers: ["Accept"] }, open), { preflight: false, allowed: true });
      assert.equal(corsCheck({ origin: "https://any.site", method: "GET", headers: [] }, { ...open, credentials: true }), { preflight: false, allowed: false });
    solution: |
      const safeHeaders = ["accept", "accept-language", "content-language", "content-type"];

      function corsCheck(request, policy) {
        const lower = list => list.map(h => h.toLowerCase());
        const simple = ["GET", "HEAD", "POST"].includes(request.method)
          && lower(request.headers).every(h => safeHeaders.includes(h));

        const wildcard = policy.origins.includes("*") && policy.credentials !== true;
        let allowed = wildcard || policy.origins.includes(request.origin);

        if (!simple && allowed) {
          const allowedHeaders = lower(policy.headers);
          allowed = policy.methods.includes(request.method)
            && lower(request.headers).every(h => allowedHeaders.includes(h));
        }
        return { preflight: !simple, allowed };
      }
    explain: |
      Заголовок `Authorization` или метод `PUT` делают запрос «непростым», и браузер сначала спрашивает сервер через `OPTIONS`. Звёздочка не работает вместе с куками: сервер, принимающий куки, должен назвать источник явно. В ASP.NET Core то же описывают `WithOrigins`, `WithMethods`, `WithHeaders` и `AllowCredentials`.
```

::::

::::traps

- **`querySelector` возвращает `null`**, если ничего не нашлось.
- **`innerHTML` с данными пользователя — XSS**, `textContent` безопасен.
- **События всплывают от цели вверх**; `capture` — сверху вниз.
- **`stopPropagation` ≠ `preventDefault`.**
- **`event.target` может быть вложенным элементом** — `closest`.
- **`removeEventListener` нужна та же функция.**
- **`fetch` не бросает на 404 и 500** — проверяйте `response.ok`.
- **CORS настраивают на сервере**; разный порт — другой источник.
- **`localStorage` хранит только строки** и доступен любому скрипту страницы.

::::

::::summary

```quiz
id: browser-recall
type: recall
prompt: Что нужно знать о DOM, событиях и сети в браузере?
answer: |
  **DOM:** querySelector/All (null, статичный NodeList), getElementById, closest, matches; createElement, append, remove; textContent vs innerHTML; classList, dataset, атрибуты vs свойства; группировать изменения, фреймворки считают минимальные изменения.
  **События:** addEventListener/removeEventListener (та же функция); target vs currentTarget; погружение → цель → всплытие, capture; stopPropagation vs preventDefault; submit у формы; делегирование через closest и contains.
  **fetch:** отклоняется только при сетевой ошибке, проверять response.ok/status; тело читается один раз; JSON в body с Content-Type; credentials.
  **CORS:** same-origin (схема + домен + порт); сервер разрешает заголовками Access-Control-Allow-*; preflight OPTIONS для непростых запросов; настраивается на сервере; защищает пользователя, а не сервер; * нельзя с куками.
  **Хранилища:** localStorage, sessionStorage (строки, JSON), куки (с каждым запросом, HttpOnly, Secure, SameSite против CSRF), IndexedDB; токены в localStorage уязвимы к XSS.
  **Middle:** простые и непростые запросы, простой запрос выполняется на сервере без разрешения — CSRF защищают отдельно.
```

::::

::::test

```quiz
id: test-nodelist-static
type: choice
part: "DOM"
prompt: Код сохранил document.querySelectorAll("li") в переменную, а потом добавил в список новый li. Появится ли он в сохранённом списке?
options:
  - "Нет: querySelectorAll возвращает статичный список на момент вызова"
  - "Да, список обновляется автоматически"
  - "Да, но только после перезагрузки"
  - "Код упадёт"
answer: 0
explain: |
  Нужен повторный вызов `querySelectorAll`.
```

```quiz
id: test-classlist
type: choice
part: "DOM"
prompt: "Как переключить класс open у элемента: добавить, если его нет, и убрать, если есть?"
options:
  - "element.classList.toggle(\"open\")"
  - "element.className = \"open\""
  - "element.style.open = true"
  - "element.setAttribute(\"open\")"
answer: 0
explain: |
  `className = "open"` перезаписал бы все остальные классы.
```

```quiz
id: test-dataset
type: choice
part: "DOM"
prompt: Как прочитать атрибут data-product-id="42" у элемента?
options:
  - "element.dataset.productId"
  - "element.data.productId"
  - "element.productId"
  - "element.dataset[\"product-id\"]"
answer: 0
explain: |
  Имена из `data-*` в `dataset` пишутся в camelCase. Значение — строка `"42"`.
```

```quiz
id: test-fragment
type: choice
part: "DOM"
prompt: Как быстрее добавить в список 1000 новых элементов?
options:
  - "Собрать их во фрагменте или массиве и вставить одним вызовом"
  - "Добавлять по одному в цикле с чтением offsetHeight после каждого"
  - "Каждый раз перезаписывать innerHTML всего списка"
  - "Добавлять с задержкой setTimeout"
answer: 0
explain: |
  Одна вставка — один пересчёт раскладки.
```

```quiz
id: test-target-current
type: choice
part: "События"
prompt: Обработчик стоит на ul, пользователь кликнул по li. Чему равны event.target и event.currentTarget?
options:
  - "target — li (где возникло событие), currentTarget — ul (чей обработчик выполняется)"
  - "Оба равны ul"
  - "Оба равны li"
  - "target — ul, currentTarget — li"
answer: 0
explain: |
  На этом различии построено делегирование событий.
```

```quiz
id: test-remove-listener
type: choice
part: "События"
prompt: Почему element.removeEventListener("click", () => save()) не снимает обработчик, добавленный как addEventListener("click", () => save())?
options:
  - "Это две разные функции: снимать нужно ту же ссылку, что передавали при добавлении"
  - "Стрелки нельзя снимать"
  - "Нужно указать третий аргумент true"
  - "Обработчики click снять нельзя"
answer: 0
explain: |
  Функцию сохраняют в переменную или используют `AbortController` с опцией `signal`.
```

```quiz
id: test-prevent-link
type: choice
part: "События"
prompt: Как в обработчике клика по ссылке не дать браузеру перейти по адресу?
options:
  - "event.preventDefault()"
  - "event.stopPropagation()"
  - "return true"
  - "event.target.remove()"
answer: 0
explain: |
  Действие браузера по умолчанию отменяет `preventDefault`.
```

```quiz
id: test-focus-bubble
type: choice
part: "События"
prompt: Нужно на форме отследить, что фокус попал в любое из её полей. Какое событие слушать на форме?
options:
  - "focusin: оно всплывает, а focus — нет"
  - "focus"
  - "click"
  - "change"
answer: 0
explain: |
  `focus` и `blur` не всплывают, у них есть всплывающие версии `focusin` и `focusout`.
```

```quiz
id: test-json-body
type: choice
part: "Сеть и хранилища"
prompt: Как отправить объект в теле POST-запроса через fetch?
options:
  - "body: JSON.stringify(obj) и заголовок Content-Type: application/json"
  - "body: obj"
  - "json: obj"
  - "Передать объект в адресе"
answer: 0
explain: |
  `fetch` не сериализует объекты сам: без `JSON.stringify` уйдёт строка `[object Object]`.
```

```quiz
id: test-cors-postman
type: choice
part: "Сеть и хранилища"
prompt: Запрос к API работает в Postman, но в браузере падает с ошибкой CORS. Почему?
options:
  - "Политику одного источника применяет только браузер; Postman её не соблюдает. Сервер должен разрешить источник страницы"
  - "Postman использует другой протокол"
  - "В браузере сломан fetch"
  - "API недоступен из браузера в принципе"
answer: 0
explain: |
  CORS защищает пользователя браузера, а не сервер.
```

```quiz
id: test-session-storage
type: choice
part: "Сеть и хранилища"
prompt: Чем sessionStorage отличается от localStorage?
options:
  - "Данные sessionStorage живут до закрытия вкладки и не видны в других вкладках; localStorage хранится постоянно"
  - "sessionStorage отправляется на сервер"
  - "sessionStorage хранит объекты"
  - "Ничем"
answer: 0
explain: |
  Оба хранят строки и доступны синхронно.
```

```quiz
id: test-preflight
type: choice
part: "Сеть и хранилища"
level: middle
prompt: Почему fetch с методом PUT вызывает в инструментах разработчика сначала запрос OPTIONS?
options:
  - "PUT — непростой метод, и браузер сначала спрашивает разрешения у сервера предварительным запросом"
  - "Браузер проверяет, доступен ли сервер"
  - "Это ошибка в коде"
  - "OPTIONS кэширует ответ"
answer: 0
explain: |
  Если сервер не ответил разрешением, основной запрос не отправится.
```

```quiz
id: test-samesite
type: choice
part: "Сеть и хранилища"
level: middle
prompt: От чего защищает атрибут куки SameSite=Lax?
options:
  - "От CSRF: кука не отправляется с запросами, которые инициирует чужой сайт (кроме переходов по ссылке)"
  - "От XSS"
  - "От перехвата трафика"
  - "От переполнения куки"
answer: 0
explain: |
  От перехвата защищает `Secure` (только HTTPS), от чтения скриптом — `HttpOnly`.
```

::::
