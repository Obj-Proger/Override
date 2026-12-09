---
id: aspnet.basics.http
title: HTTP и REST
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 1
requires: [csharp.async.cancellation]
quickCheck: [idempotent, status-codes, put-patch, rest-uri]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-retry
type: choice
prompt: Клиент отправил запрос «создать заказ», а ответ не пришёл из-за обрыва связи. Почему опасно просто повторить запрос?
options:
  - "Первый запрос мог дойти и выполниться — повтор создаст второй заказ"
  - "Сервер запрещает повторять запросы"
  - "Повтор всегда приходит быстрее первого"
  - "Ничем не опасно"
answer: 0
explain: |
  Клиент не знает, дошёл ли запрос. Безопасно повторять только идемпотентные запросы — те, у которых повтор ничего не меняет.
```

::::

::::part Запрос и ответ

### Как выглядит HTTP

**HTTP** — текстовый протокол «запрос — ответ». Клиент (браузер, мобильное приложение, другой сервис) отправляет запрос, сервер возвращает ответ. Каждый запрос самостоятелен: сервер не обязан помнить предыдущие.

Запрос:

```text
POST /api/orders?notify=true HTTP/1.1
Host: shop.example.com
Content-Type: application/json
Authorization: Bearer eyJhbGciOi...

{"productId": 7, "qty": 2}
```

- **стартовая строка** — метод, путь с параметрами запроса (query string после `?`) и версия протокола;
- **заголовки** — пары `Имя: значение`, имена нечувствительны к регистру;
- пустая строка;
- **тело** — данные, у `GET` обычно отсутствует.

Ответ:

```text
HTTP/1.1 201 Created
Content-Type: application/json
Location: /api/orders/42

{"id": 42, "status": "new"}
```

Стартовая строка ответа — версия, **код состояния** и его описание.

### Важные заголовки

| Заголовок | Зачем |
|---|---|
| `Content-Type` | формат тела: `application/json`, `text/html`, `multipart/form-data` |
| `Accept` | какие форматы клиент готов принять |
| `Authorization` | учётные данные: `Bearer <токен>` |
| `Location` | адрес созданного ресурса (с `201`) или куда перейти (с `3xx`) |
| `Cache-Control` | можно ли кешировать ответ и сколько |
| `ETag` / `If-None-Match` | версия ресурса и условный запрос «отдай, только если изменилось» |
| `Cookie` / `Set-Cookie` | куки: сервер ставит, браузер присылает обратно |

### HTTPS и версии

**HTTPS** — тот же HTTP поверх TLS: трафик шифруется, и клиент проверяет сертификат сервера. Без него токены и пароли видны всем на пути запроса.

HTTP/1.1 — текст, один запрос за раз в соединении. **HTTP/2** — двоичный, много запросов параллельно в одном соединении, сжатие заголовков; на нём работает gRPC. **HTTP/3** — поверх UDP (QUIC), быстрее на нестабильных сетях. Смысл методов, кодов и заголовков во всех версиях одинаков.

В ASP.NET Core всё это доступно через `HttpContext`: `context.Request.Method`, `context.Request.Path`, `context.Request.Query["notify"]`, `context.Request.Headers["Authorization"]`, `context.Response.StatusCode`.

```quiz
id: request-parts
type: choice
prompt: "Где в запросе GET /api/products?category=books&page=2 находятся параметры category и page?"
options:
  - "В строке запроса (query string) после знака ?"
  - "В заголовках"
  - "В теле запроса"
  - "В коде состояния"
answer: 0
explain: |
  Параметры после `?` — часть адреса. В ASP.NET Core они доступны через `Request.Query`.
variants:
  - prompt: Какой заголовок сообщает серверу формат тела запроса?
    options:
      - "Content-Type"
      - "Accept"
      - "Host"
      - "Location"
    answer: 0
    explain: |
      `Content-Type` описывает тело того сообщения, где он стоит. `Accept` — какие форматы клиент хочет получить в ответ.
```

```quiz
id: https-why
type: choice
prompt: Что даёт HTTPS по сравнению с HTTP?
options:
  - "Шифрование трафика и проверку, что клиент говорит с настоящим сервером"
  - "Более быструю передачу данных"
  - "Новые методы запросов"
  - "Автоматическую авторизацию пользователей"
answer: 0
explain: |
  TLS шифрует запросы и ответы, а сертификат подтверждает подлинность сервера. Сам протокол HTTP внутри не меняется.
```

```quiz
id: stateless
type: choice
prompt: Что значит, что HTTP не хранит состояние (stateless)?
options:
  - "Каждый запрос несёт всё нужное для его обработки; сервер не обязан помнить предыдущие"
  - "Сервер не может хранить данные в базе"
  - "Запросы нельзя повторять"
  - "Ответы нельзя кешировать"
answer: 0
explain: |
  Поэтому, например, пользователь передаёт токен или куку в каждом запросе. Это упрощает масштабирование: любой экземпляр сервиса может обработать любой запрос.
```

::::

::::part Методы и коды состояния

### Методы

| Метод | Назначение | Безопасный | Идемпотентный |
|---|---|---|---|
| `GET` | получить ресурс | да | да |
| `POST` | создать ресурс, выполнить действие | нет | **нет** |
| `PUT` | заменить ресурс целиком (или создать по известному адресу) | нет | да |
| `PATCH` | изменить часть ресурса | нет | не обязательно |
| `DELETE` | удалить ресурс | нет | да |
| `HEAD` | как `GET`, но без тела | да | да |
| `OPTIONS` | какие методы разрешены (используется в CORS) | да | да |

**Безопасный** метод не меняет состояние сервера. **Идемпотентный** — повтор запроса даёт тот же результат на сервере, что и один запрос. `DELETE /orders/42` дважды — заказ всё равно удалён (второй раз может вернуться `404`, но состояние то же). `POST /orders` дважды — два заказа.

Отсюда практическое правило: клиенты и прокси **автоматически повторяют** только идемпотентные запросы.

### PUT и PATCH

`PUT /users/5` с телом `{"name": "Анна"}` **заменяет** пользователя целиком — поля, которых нет в теле, станут пустыми или значениями по умолчанию. `PATCH /users/5` с тем же телом меняет **только** имя.

### Коды состояния

- **2xx — успех**: `200 OK`, `201 Created` (создан, адрес в `Location`), `204 No Content` (успех без тела — часто после `DELETE` и `PUT`).
- **3xx — перенаправление**: `301` (навсегда), `302` (временно), `304 Not Modified` (у клиента актуальная копия).
- **4xx — ошибка клиента**: `400 Bad Request` (неверный формат или данные), `401 Unauthorized` (не представился — нет или неверный токен), `403 Forbidden` (представился, но прав нет), `404 Not Found`, `405 Method Not Allowed`, `409 Conflict` (конфликт с текущим состоянием: дубликат, версия устарела), `422 Unprocessable Entity` (формат верный, данные нарушают правила), `429 Too Many Requests`.
- **5xx — ошибка сервера**: `500 Internal Server Error` (необработанное исключение), `502 Bad Gateway` и `503 Service Unavailable` (проблемы с вышестоящим сервисом или перегрузка), `504 Gateway Timeout`.

Самая частая путаница — **401 и 403**: 401 — «кто вы?», 403 — «я знаю, кто вы, но вам нельзя».

```quiz
id: idempotent
type: choice
prompt: Какой метод НЕ является идемпотентным?
options:
  - "POST"
  - "PUT"
  - "DELETE"
  - "GET"
answer: 0
explain: |
  Два одинаковых `POST /orders` создадут два заказа. Повтор `PUT` и `DELETE` оставляет сервер в том же состоянии.
variants:
  - prompt: Какой метод безопасен — не меняет состояние сервера?
    options:
      - "GET"
      - "DELETE"
      - "PUT"
      - "POST"
    answer: 0
    explain: |
      Безопасные методы — `GET`, `HEAD`, `OPTIONS`. `PUT` и `DELETE` идемпотентны, но меняют данные.
```

```quiz
id: status-codes
type: choice
prompt: Пользователь вошёл в систему, но пытается удалить чужой заказ. Какой код вернуть?
options:
  - "403 Forbidden"
  - "401 Unauthorized"
  - "404 Not Found"
  - "500 Internal Server Error"
answer: 0
explain: |
  Пользователь известен, но прав на действие нет. `401` означает, что он не представился. Иногда возвращают `404`, чтобы не раскрывать, что заказ существует, — но классический ответ на «нельзя» — `403`.
variants:
  - prompt: Запрос успешно создал новый заказ. Какой код и заголовок вернуть?
    options:
      - "201 Created и Location с адресом заказа"
      - "200 OK без заголовков"
      - "204 No Content"
      - "302 Found и Location"
    answer: 0
    explain: |
      `201` сообщает о создании ресурса, а `Location` — где его найти.
```

```quiz
id: put-patch
type: choice
prompt: "Пользователь сейчас {\"name\": \"Анна\", \"city\": \"Казань\"}. Пришёл PUT /users/5 с телом {\"name\": \"Аня\"}. Каким станет ресурс по смыслу PUT?"
options:
  - "{\"name\": \"Аня\"} — city потерян, PUT заменяет ресурс целиком"
  - "{\"name\": \"Аня\", \"city\": \"Казань\"}"
  - "Ничего не изменится"
  - "Ошибка 400"
answer: 0
explain: |
  `PUT` передаёт полное новое состояние ресурса. Чтобы изменить только имя, используют `PATCH`.
variants:
  - prompt: "Пользователь сейчас {\"name\": \"Анна\", \"city\": \"Казань\"}. Пришёл PATCH /users/5 с телом {\"name\": \"Аня\"}. Каким станет ресурс?"
    options:
      - "{\"name\": \"Аня\", \"city\": \"Казань\"}"
      - "{\"name\": \"Аня\"}"
      - "Ничего не изменится"
      - "Ошибка 405"
    answer: 0
    explain: |
      `PATCH` меняет только переданные поля, остальное остаётся.
```

::::

::::part REST

### Принципы

**REST** — стиль проектирования API поверх HTTP:

- данные — это **ресурсы** с адресами: `/orders`, `/orders/42`, `/customers/7/orders`;
- действие задаёт **метод**, а не адрес: `DELETE /orders/42`, а не `POST /deleteOrder?id=42`;
- сервер **не хранит состояние** клиента между запросами;
- результат — **код состояния** и представление ресурса (обычно JSON).

### Адреса

| Хорошо | Плохо | Почему |
|---|---|---|
| `GET /orders` | `GET /getOrders` | действие — в методе |
| `GET /orders/42` | `GET /order?id=42` | ресурс — в пути, коллекция во множественном числе |
| `GET /customers/7/orders` | `GET /orders/customer/7` | вложенность показывает принадлежность |
| `GET /orders?status=new&page=2` | `GET /orders/new/2` | фильтры и страницы — в query string |
| `POST /orders/42/cancel` | — | действие, которое не ложится на CRUD, допустимо как подресурс |

Ответы на типовые запросы:

- `GET /orders/42` → `200` с заказом или `404`;
- `POST /orders` → `201` с `Location: /orders/43`;
- `PUT /orders/42` → `200` с ресурсом или `204`;
- `DELETE /orders/42` → `204`.

### Версионирование

Ломающие изменения (переименовали поле, изменили смысл) выпускают новой версией, а старую поддерживают, пока клиенты не перейдут: `/api/v2/orders`, заголовок или параметр `api-version`. Добавление нового необязательного поля — не ломающее изменение.

```quiz
id: rest-uri
type: choice
prompt: Какой адрес лучше соответствует REST для удаления комментария 15 у статьи 3?
options:
  - "DELETE /articles/3/comments/15"
  - "POST /deleteComment?article=3&id=15"
  - "GET /articles/3/comments/15/delete"
  - "DELETE /deleteComments/15"
answer: 0
explain: |
  Ресурс задаётся путём, действие — методом. `GET` вообще не должен ничего удалять: браузеры и поисковые роботы свободно переходят по ссылкам.
variants:
  - prompt: Как по REST запросить вторую страницу новых заказов?
    options:
      - "GET /orders?status=new&page=2"
      - "GET /getNewOrders/2"
      - "POST /orders/search/new/page/2"
      - "GET /orders/new/page2"
    answer: 0
    explain: |
      Фильтры, сортировка и пагинация — параметры коллекции, их передают в query string.
```

```quiz
id: delete-response
type: choice
prompt: Что обычно возвращает успешный DELETE /orders/42?
options:
  - "204 No Content"
  - "201 Created"
  - "302 Found"
  - "400 Bad Request"
answer: 0
explain: |
  Удаление прошло, возвращать нечего. Допустим и `200` с телом, если API показывает удалённый ресурс.
```

:::level middle

### Ключ идемпотентности

Чтобы `POST` можно было безопасно повторять, клиент генерирует уникальный ключ и отправляет его в заголовке `Idempotency-Key`. Сервер запоминает ключ вместе с результатом: повтор с тем же ключом возвращает сохранённый ответ, а не создаёт второй заказ. Так работают платёжные API.

### ETag и оптимистическая конкурентность

Сервер отдаёт версию ресурса в `ETag`. Клиент при изменении присылает `If-Match: "<etag>"`; если ресурс успел измениться, сервер отвечает `412 Precondition Failed`. Для чтения `If-None-Match` позволяет вернуть `304` без тела, если у клиента актуальная копия.

```quiz
id: idempotency-key
type: choice
level: middle
prompt: Зачем платёжному API заголовок Idempotency-Key у POST /payments?
options:
  - "Чтобы повтор запроса после обрыва связи вернул сохранённый результат, а не провёл платёж второй раз"
  - "Чтобы зашифровать платёж"
  - "Чтобы ускорить обработку"
  - "Чтобы POST стал безопасным методом"
answer: 0
explain: |
  Сервер хранит соответствие «ключ → результат». Повтор с тем же ключом не выполняет операцию заново.
```

:::

::::

::::practice

```quiz
id: parse-request-task
type: code
lang: csharp
prompt: |
  Допишите метод `Parse`: он разбирает текст HTTP-запроса (строки разделены `"\r\n"`) до пустой строки и возвращает `RawRequest` с методом, путём **без** query string, самой query string (без `?`, пустая строка, если её нет) и заголовками. Имена заголовков нечувствительны к регистру; значение — всё после первого `:`, без пробелов по краям.
starter: |
  public class RawRequest
  {
      public string Method { get; set; } = "";
      public string Path { get; set; } = "";
      public string Query { get; set; } = "";
      public Dictionary<string, string> Headers { get; } = new(StringComparer.OrdinalIgnoreCase);
  }

  public static class RequestParser
  {
      public static RawRequest Parse(string text)
      {
      }
  }
tests: |
  var r = RequestParser.Parse("GET /api/orders?status=new&page=2 HTTP/1.1\r\nHost: shop.example.com\r\nAccept:  application/json \r\nX-Time: 10:30\r\n\r\n");
  Assert.Equal("GET", r.Method);
  Assert.Equal("/api/orders", r.Path);
  Assert.Equal("status=new&page=2", r.Query);
  Assert.Equal("shop.example.com", r.Headers["host"]);
  Assert.Equal("application/json", r.Headers["ACCEPT"]);
  Assert.Equal("10:30", r.Headers["x-time"]);
  var p = RequestParser.Parse("POST /api/orders HTTP/1.1\r\nContent-Type: application/json\r\n\r\n{\"qty\": 2}");
  Assert.Equal("POST", p.Method);
  Assert.Equal("/api/orders", p.Path);
  Assert.Equal("", p.Query);
  Assert.Equal(1, p.Headers.Count);
solution: |
  public class RawRequest
  {
      public string Method { get; set; } = "";
      public string Path { get; set; } = "";
      public string Query { get; set; } = "";
      public Dictionary<string, string> Headers { get; } = new(StringComparer.OrdinalIgnoreCase);
  }

  public static class RequestParser
  {
      public static RawRequest Parse(string text)
      {
          var lines = text.Split("\r\n");
          var start = lines[0].Split(' ');
          var request = new RawRequest { Method = start[0] };

          var target = start[1];
          int mark = target.IndexOf('?');
          request.Path = mark < 0 ? target : target[..mark];
          request.Query = mark < 0 ? "" : target[(mark + 1)..];

          for (int i = 1; i < lines.Length && lines[i] != ""; i++)
          {
              int colon = lines[i].IndexOf(':');
              request.Headers[lines[i][..colon].Trim()] = lines[i][(colon + 1)..].Trim();
          }
          return request;
      }
  }
explain: |
  Заголовки заканчиваются пустой строкой — дальше тело, его разбирать не нужно. Значение режется по **первому** двоеточию: в `X-Time: 10:30` двоеточие есть и в значении. Словарь с `StringComparer.OrdinalIgnoreCase` делает имена нечувствительными к регистру — так же устроены заголовки в ASP.NET Core.
variants:
  - prompt: |
      Допишите метод `Parse`: он разбирает query string (без `?`) вида `"tag=a&tag=b&q=x%20y"` в словарь, где у каждого параметра список значений в порядке появления — параметр может повторяться. Значения и имена декодируйте `Uri.UnescapeDataString`, а `+` перед этим замените на пробел. Пара без `=` (`"flag"`) даёт пустое значение. Пустая строка — пустой словарь.
    starter: |
      public static class QueryParser
      {
          public static Dictionary<string, List<string>> Parse(string query)
          {
          }
      }
    tests: |
      var q = QueryParser.Parse("tag=a&tag=b&q=x%20y&name=%D0%90%D0%BD%D0%BD%D0%B0&city=New+York&flag");
      Assert.Equal(new List<string> { "a", "b" }, q["tag"]);
      Assert.Equal(new List<string> { "x y" }, q["q"]);
      Assert.Equal(new List<string> { "Анна" }, q["name"]);
      Assert.Equal(new List<string> { "New York" }, q["city"]);
      Assert.Equal(new List<string> { "" }, q["flag"]);
      Assert.Equal(5, q.Count);
      Assert.Equal(0, QueryParser.Parse("").Count);
    solution: |
      public static class QueryParser
      {
          public static Dictionary<string, List<string>> Parse(string query)
          {
              var result = new Dictionary<string, List<string>>();
              foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
              {
                  int eq = pair.IndexOf('=');
                  var name = Decode(eq < 0 ? pair : pair[..eq]);
                  var value = eq < 0 ? "" : Decode(pair[(eq + 1)..]);
                  if (!result.TryGetValue(name, out var values))
                      result[name] = values = new List<string>();
                  values.Add(value);
              }
              return result;
          }

          private static string Decode(string s) => Uri.UnescapeDataString(s.Replace('+', ' '));
      }
    explain: |
      Параметр может повторяться (`tag=a&tag=b`), поэтому значение — список; в ASP.NET Core `Request.Query["tag"]` тоже возвращает набор `StringValues`. Кириллица и пробелы в адресе передаются в процентной кодировке UTF-8, а `+` в query string по традиции форм означает пробел.
```

```quiz
id: etag-task
type: code
lang: csharp
prompt: |
  Допишите метод `Status` для условного `GET`: он получает текущий `etag` ресурса (в кавычках, например `"\"v7\""`) и значение заголовка `If-None-Match` (может быть `null`). Верните `304`, если заголовок равен `*` или содержит текущий ETag среди значений через запятую (пробелы вокруг значений игнорируйте); иначе — `200`.
starter: |
  public static class Conditional
  {
      public static int Status(string etag, string? ifNoneMatch)
      {
      }
  }
tests: |
  Assert.Equal(200, Conditional.Status("\"v7\"", null));
  Assert.Equal(304, Conditional.Status("\"v7\"", "\"v7\""));
  Assert.Equal(200, Conditional.Status("\"v7\"", "\"v6\""));
  Assert.Equal(304, Conditional.Status("\"v7\"", "\"v5\", \"v7\" ,\"v9\""));
  Assert.Equal(304, Conditional.Status("\"v7\"", "*"));
  Assert.Equal(200, Conditional.Status("\"v7\"", "\"v70\""));
solution: |
  public static class Conditional
  {
      public static int Status(string etag, string? ifNoneMatch)
      {
          if (ifNoneMatch is null)
              return 200;
          if (ifNoneMatch.Trim() == "*")
              return 304;
          foreach (var tag in ifNoneMatch.Split(','))
              if (tag.Trim() == etag)
                  return 304;
          return 200;
      }
  }
explain: |
  `304 Not Modified` возвращается без тела: клиент берёт ресурс из своего кеша. Сравнивать нужно значения целиком после разбиения, а не `Contains` по строке — иначе `"v7"` нашёлся бы внутри `"v70"`.
variants:
  - prompt: |
      Допишите метод `Status` для условного изменения (`PUT` с оптимистической конкурентностью): он получает текущий `etag` ресурса и значение заголовка `If-Match` (может быть `null`). Если заголовка нет — верните `428` (Precondition Required: API требует версию). Если заголовок равен `*` или текущий ETag есть среди значений через запятую (пробелы игнорируйте) — `204`, изменение разрешено. Иначе — `412` (Precondition Failed: ресурс уже изменили).
    starter: |
      public static class Conditional
      {
          public static int Status(string etag, string? ifMatch)
          {
          }
      }
    tests: |
      Assert.Equal(428, Conditional.Status("\"v7\"", null));
      Assert.Equal(204, Conditional.Status("\"v7\"", "\"v7\""));
      Assert.Equal(412, Conditional.Status("\"v7\"", "\"v6\""));
      Assert.Equal(204, Conditional.Status("\"v7\"", "\"v5\" , \"v7\""));
      Assert.Equal(204, Conditional.Status("\"v7\"", "*"));
      Assert.Equal(412, Conditional.Status("\"v7\"", "\"v70\""));
    solution: |
      public static class Conditional
      {
          public static int Status(string etag, string? ifMatch)
          {
              if (ifMatch is null)
                  return 428;
              if (ifMatch.Trim() == "*")
                  return 204;
              foreach (var tag in ifMatch.Split(','))
                  if (tag.Trim() == etag)
                      return 204;
              return 412;
          }
      }
    explain: |
      Клиент присылает версию, которую видел. Если на сервере она другая, кто-то успел изменить ресурс — изменение отвергается с `412`, и клиент перечитывает данные. Это та же оптимистическая блокировка, что с номером версии в базе.
```

::::

::::traps

- **POST не идемпотентен** — повтор создаёт второй ресурс; автоматически повторяют только идемпотентные запросы.
- **401 — не представился, 403 — нет прав.**
- **PUT заменяет целиком, PATCH — частично.**
- **`201 Created` — с `Location`**, `204` — без тела.
- **`GET` ничего не меняет** — никаких `/delete` по ссылке.
- **Действие — в методе, ресурс — в пути**, фильтры и страницы — в query string.
- **4xx — виноват клиент, 5xx — сервер**: необработанное исключение — `500`, не `400`.
- **Имена заголовков нечувствительны к регистру.**

::::

::::summary

```quiz
id: http-recall
type: recall
prompt: Что нужно знать про HTTP и REST?
answer: |
  **HTTP:** запрос (метод, путь + query string, версия; заголовки; пустая строка; тело) и ответ (код состояния, заголовки, тело). Stateless. HTTPS — HTTP поверх TLS. HTTP/2 — мультиплексирование, HTTP/3 — QUIC.
  **Заголовки:** Content-Type, Accept, Authorization, Location, Cache-Control, ETag/If-None-Match/If-Match, Cookie/Set-Cookie; имена без учёта регистра.
  **Методы:** GET (безопасный, идемпотентный), POST (не идемпотентный), PUT (замена, идемпотентный), PATCH (частично), DELETE (идемпотентный), HEAD, OPTIONS.
  **Коды:** 200, 201 + Location, 204; 301/302/304; 400, 401 (не представился), 403 (нет прав), 404, 405, 409, 422, 429; 500, 502, 503, 504.
  **REST:** ресурсы во множественном числе (`/orders/42`), действие — метод, вложенность (`/customers/7/orders`), фильтры и пагинация — query string; версионирование ломающих изменений.
  **Middle:** Idempotency-Key для безопасного повтора POST; ETag + If-Match → 412 (оптимистическая конкурентность), If-None-Match → 304.
```

::::

::::test

```quiz
id: test-structure
type: choice
part: "Запрос и ответ"
prompt: Как сервер понимает, где заканчиваются заголовки HTTP/1.1 запроса и начинается тело?
options:
  - "По пустой строке после заголовков"
  - "По заголовку Host"
  - "По первой фигурной скобке"
  - "Тело всегда идёт в отдельном запросе"
answer: 0
explain: |
  После стартовой строки идут заголовки, затем пустая строка, затем тело. Его длину задаёт `Content-Length` или передача частями.
```

```quiz
id: test-accept
type: choice
part: "Запрос и ответ"
prompt: Клиент прислал Accept application/json. Что это значит?
options:
  - "Клиент хочет получить ответ в формате JSON"
  - "Тело запроса — JSON"
  - "Клиент авторизован"
  - "Сервер обязан вернуть 201"
answer: 0
explain: |
  `Accept` — пожелание к формату ответа. Формат тела самого запроса описывает `Content-Type`.
```

```quiz
id: test-location
type: choice
part: "Запрос и ответ"
prompt: Для чего заголовок Location в ответе 201 Created?
options:
  - "Указывает адрес созданного ресурса"
  - "Указывает город сервера"
  - "Перенаправляет клиента на главную страницу"
  - "Содержит токен доступа"
answer: 0
explain: |
  Клиент может сразу запросить созданный ресурс по этому адресу.
```

```quiz
id: test-headers-case
type: choice
part: "Запрос и ответ"
prompt: Сервер получил заголовок content-type в нижнем регистре. Это то же, что Content-Type?
options:
  - "Да, имена заголовков HTTP нечувствительны к регистру"
  - "Нет, это разные заголовки"
  - "Только в HTTP/2"
  - "Только для GET"
answer: 0
explain: |
  В HTTP/2 имена заголовков вообще передаются в нижнем регистре. ASP.NET Core сравнивает их без учёта регистра.
```

```quiz
id: test-idempotent-delete
type: choice
part: "Методы и коды состояния"
prompt: Почему DELETE считается идемпотентным, если второй вызов может вернуть 404?
options:
  - "Идемпотентность — про состояние сервера: после одного или двух вызовов ресурс одинаково удалён"
  - "Не считается"
  - "Потому что DELETE ничего не меняет"
  - "Потому что 404 — успешный код"
answer: 0
explain: |
  Ответы могут различаться, важно, что повтор не меняет результат на сервере.
```

```quiz
id: test-401
type: choice
part: "Методы и коды состояния"
prompt: Запрос пришёл без токена к API, где нужен вход. Какой код вернуть?
options:
  - "401 Unauthorized"
  - "403 Forbidden"
  - "400 Bad Request"
  - "404 Not Found"
answer: 0
explain: |
  Пользователь не представился. Название кода историческое: по смыслу это «не аутентифицирован».
```

```quiz
id: test-409
type: choice
part: "Методы и коды состояния"
prompt: При регистрации указан email, который уже занят. Какой код подходит лучше всего?
options:
  - "409 Conflict"
  - "500 Internal Server Error"
  - "201 Created"
  - "405 Method Not Allowed"
answer: 0
explain: |
  Запрос корректен по формату, но конфликтует с текущим состоянием данных. Часто используют и `400`/`422` с описанием ошибки — главное, не `500`.
```

```quiz
id: test-5xx
type: choice
part: "Методы и коды состояния"
prompt: В обработчике запроса вылетело необработанное исключение NullReferenceException. Что получит клиент?
options:
  - "500 Internal Server Error"
  - "400 Bad Request"
  - "404 Not Found"
  - "200 OK с пустым телом"
answer: 0
explain: |
  Ошибка в коде сервера — 5xx. Коды 4xx означают, что неправ клиент.
```

```quiz
id: test-304
type: choice
part: "Методы и коды состояния"
prompt: Что означает ответ 304 Not Modified?
options:
  - "Копия ресурса у клиента актуальна, тело не передаётся"
  - "Ресурс нельзя изменить"
  - "Изменение не удалось"
  - "Ресурс перемещён навсегда"
answer: 0
explain: |
  Это ответ на условный запрос с `If-None-Match` или `If-Modified-Since`. Экономит трафик.
```

```quiz
id: test-rest-verbs
type: choice
part: "REST"
prompt: Что нарушает принципы REST?
options:
  - "POST /api/getUserById с id в теле"
  - "GET /api/users/5"
  - "DELETE /api/users/5"
  - "GET /api/users?city=Kazan"
answer: 0
explain: |
  Действие спрятано в адресе, а для чтения используется `POST`. По REST это `GET /api/users/5`.
```

```quiz
id: test-breaking
type: multi
part: "REST"
prompt: Какие изменения API ломают существующих клиентов и требуют новой версии?
options:
  - "Переименовать поле ответа customerName в clientName"
  - "Сделать необязательный параметр запроса обязательным"
  - "Изменить тип поля total с числа на строку"
  - "Добавить в ответ новое необязательное поле"
answer: [0, 1, 2]
explain: |
  Клиенты обычно игнорируют незнакомые поля, поэтому добавление нового поля — не ломающее изменение.
```

```quiz
id: test-etag-412
type: choice
part: "REST"
level: middle
prompt: Клиент отправил PUT с If-Match, но ETag ресурса на сервере уже другой. Какой код вернуть?
options:
  - "412 Precondition Failed"
  - "304 Not Modified"
  - "201 Created"
  - "500 Internal Server Error"
answer: 0
explain: |
  Условие запроса не выполнено: ресурс изменили с тех пор, как клиент его читал. Клиент перечитывает данные и решает, что делать.
```

```quiz
id: test-idempotency-key
type: choice
part: "REST"
level: middle
prompt: Как сервер обрабатывает повторный POST с тем же Idempotency-Key?
options:
  - "Возвращает сохранённый результат первого запроса, не выполняя операцию снова"
  - "Выполняет операцию ещё раз"
  - "Всегда возвращает 400"
  - "Удаляет результат первого запроса"
answer: 0
explain: |
  Для этого сервер хранит ключи с результатами некоторое время — например, сутки.
```

::::
