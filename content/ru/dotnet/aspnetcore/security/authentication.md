---
id: aspnet.security.authentication
title: "Аутентификация: cookie и JWT"
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 1
requires: [aspnet.basics.middleware, aspnet.infra.config]
quickCheck: [authn-vs-authz, jwt-readable, jwt-revoke, password-hash]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-who
type: choice
prompt: HTTP не хранит состояние между запросами. Как сервер узнаёт, что второй запрос пришёл от того же пользователя, что вошёл первым?
options:
  - "Клиент в каждом запросе присылает доказательство входа — cookie или токен, выданные при входе"
  - "Сервер запоминает IP-адрес"
  - "Браузер сам сообщает имя пользователя"
  - "Никак, пользователь вводит пароль в каждом запросе"
answer: 0
explain: |
  После проверки пароля сервер выдаёт клиенту что-то, что тот прикладывает к каждому запросу. IP-адрес ненадёжен: за одним адресом может быть много людей, а у одного человека адрес меняется.
```

::::

::::part Аутентификация и схемы

### Два разных вопроса

- **Аутентификация** (authentication) — «кто ты?». Сервер проверяет доказательство (пароль, cookie, токен) и устанавливает личность.
- **Авторизация** (authorization) — «что тебе можно?». Сервер решает, разрешено ли установленной личности это действие.

Сначала аутентификация, потом авторизация. Неизвестному нельзя ничего, кроме открытых страниц.

### Claims

Личность в .NET описывается набором **утверждений** (claims) — пар «тип → значение»:

```
sub   = 42
name  = anna
email = anna@mail.ru
role  = Admin
```

- `Claim` — одно утверждение;
- `ClaimsIdentity` — набор утверждений от одного источника (cookie, токена);
- `ClaimsPrincipal` — пользователь целиком; в обработчике доступен как `HttpContext.User` (в контроллере — `User`).

```csharp
app.MapGet("/me", (ClaimsPrincipal user) => new
{
    Id = user.FindFirstValue(ClaimTypes.NameIdentifier),
    Name = user.Identity?.Name,
    IsAdmin = user.IsInRole("Admin"),
});
```

Для анонимного запроса `User` не `null`: это пустой principal с `Identity.IsAuthenticated == false`.

### Схемы и middleware

Способ аутентификации называется **схемой** (scheme): `Cookies`, `Bearer`. Схемы регистрируются в контейнере, а работают через middleware:

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => { /* настройки проверки */ });
builder.Services.AddAuthorization();

app.UseAuthentication();  // кто ты: заполняет HttpContext.User
app.UseAuthorization();   // можно ли: проверяет [Authorize]
app.MapControllers();
```

`UseAuthentication` читает cookie или заголовок `Authorization`, проверяет их и заполняет `HttpContext.User`. Сам он запросы не отклоняет — это делает авторизация.

### Challenge и Forbid

Когда авторизация отказывает, схема решает, как ответить:

- **Challenge** — пользователь не аутентифицирован. JWT-схема отвечает **401**, cookie-схема перенаправляет на страницу входа.
- **Forbid** — пользователь известен, но прав нет. **403** (cookie-схема перенаправляет на страницу «доступ запрещён»).

```quiz
id: authn-vs-authz
type: choice
prompt: Запрос пришёл с действительным токеном пользователя anna, но anna пытается открыть админку. На каком этапе и с каким кодом откажет сервер?
options:
  - "Авторизация, 403 — личность установлена, но прав нет"
  - "Аутентификация, 401 — токен неверный"
  - "Аутентификация, 403"
  - "Маршрутизация, 404"
answer: 0
explain: |
  Аутентификация прошла: токен действителен. Отказывает авторизация, и это Forbid — 403.
variants:
  - prompt: Запрос к закрытой конечной точке пришёл без заголовка Authorization. Что ответит API с JWT-схемой?
    options:
      - "401 — пользователь не аутентифицирован (Challenge)"
      - "403 — прав нет (Forbid)"
      - "404"
      - "200 с пустым телом"
    explain: |
      Без токена личность не установлена. Это Challenge, а JWT-схема отвечает на него кодом 401.
```

```quiz
id: middleware-auth-order
type: parsons
prompt: Расставьте строки конвейера в правильном порядке.
lines:
  - "app.UseRouting();"
  - "app.UseAuthentication();"
  - "app.UseAuthorization();"
  - "app.MapControllers();"
explain: |
  Маршрутизация выбирает конечную точку (и её атрибуты), аутентификация устанавливает личность, авторизация проверяет права, и только потом выполняется конечная точка.
```

::::

::::part Cookie

### Как работает вход через cookie

1. Пользователь отправляет логин и пароль.
2. Сервер проверяет их, собирает `ClaimsPrincipal` и вызывает `SignInAsync`.
3. Обработчик схемы сериализует утверждения, **шифрует и подписывает** их и кладёт в cookie ответа.
4. Браузер сам прикладывает cookie ко всем следующим запросам на этот сайт.
5. `UseAuthentication` расшифровывает cookie и восстанавливает `User`.

```csharp
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/login";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
    });

app.MapPost("/login", async (LoginDto dto, HttpContext http, UserStore users) =>
{
    var user = await users.CheckPasswordAsync(dto.Email, dto.Password);
    if (user is null) return Results.Unauthorized();

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name, user.Email),
    };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await http.SignInAsync(new ClaimsPrincipal(identity));
    return Results.NoContent();
});
```

Выход — `SignOutAsync()`: сервер велит браузеру удалить cookie.

### Защита cookie

Содержимое cookie шифрует **Data Protection** — подсистема ASP.NET Core с ключами на сервере. Подделать или прочитать cookie без ключей нельзя. Если приложение запущено в нескольких экземплярах, ключи должны быть общими (в базе, Redis, хранилище), иначе cookie от одного экземпляра не примет другой.

Флаги cookie:

- **HttpOnly** — JavaScript страницы не может прочитать cookie (защита от кражи через XSS). Включён по умолчанию.
- **Secure** — cookie отправляется только по HTTPS.
- **SameSite** — отправлять ли cookie, если запрос инициирован другим сайтом. `Lax` (по умолчанию) не отправляет её с POST-запросами с чужих сайтов.

### CSRF

Браузер прикладывает cookie **автоматически** — даже к запросу, который отправила чужая страница (форма на сайте злоумышленника, отправляющая POST на ваш сайт). Это атака **CSRF** (подделка межсайтового запроса). Защита: `SameSite`, а для форм — **antiforgery-токен**: скрытое поле, которое знает только ваша страница.

### Время жизни

`ExpireTimeSpan` — сколько живёт сессия (по умолчанию 14 дней). При `SlidingExpiration` (включено по умолчанию) срок продлевается, если пользователь активен и прошло больше половины срока.

```quiz
id: httponly
type: choice
prompt: Что даёт флаг HttpOnly у cookie аутентификации?
options:
  - "JavaScript на странице не может прочитать cookie — внедрённый скрипт (XSS) не украдёт сессию"
  - "Cookie отправляется только по HTTP, без HTTPS"
  - "Cookie не отправляется на другие сайты"
  - "Cookie удаляется при закрытии вкладки"
answer: 0
explain: |
  Браузер по-прежнему отправляет cookie с запросами, но `document.cookie` её не видит. Отправку только по HTTPS задаёт флаг `Secure`.
```

```quiz
id: csrf
type: choice
prompt: Почему для сайтов с аутентификацией через cookie актуальна атака CSRF, а для API с токеном в заголовке Authorization — практически нет?
options:
  - "Браузер прикладывает cookie к запросу автоматически, даже если его отправила чужая страница, а заголовок Authorization сам не добавляет"
  - "Cookie передаются без шифрования"
  - "Токены нельзя украсть"
  - "CSRF бывает только в GET-запросах"
answer: 0
explain: |
  CSRF эксплуатирует автоматическую отправку cookie. Токен в заголовке нужно приложить явно из кода страницы, а чужая страница его не знает.
```

::::

::::part JWT

### Токен вместо сессии

Мобильному приложению или другому сервису cookie неудобны. Им выдают **токен доступа** (access token), который клиент сам прикладывает к запросам:

```http
GET /api/orders HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiI0MiIsImV4cCI6MTc2NTM2MDAwMH0.4pLk…
```

Чаще всего это **JWT** (JSON Web Token).

### Из чего состоит JWT

Три части через точку: `header.payload.signature`. Первые две — JSON, закодированный **base64url** (base64, где `+` → `-`, `/` → `_`, без `=` в конце):

```
header:  {"alg":"HS256","typ":"JWT"}
payload: {"sub":"42","role":"Admin","iss":"shop","aud":"shop-api","exp":1765360000}
```

**Подпись** — HMAC-SHA256 от `header.payload` на секретном ключе (HS256) или подпись закрытым ключом RSA/ECDSA (RS256, ES256). Сервер пересчитывает подпись и так убеждается, что токен выпустил он и его не меняли.

Важно: **JWT подписан, но не зашифрован**. Любой может раскодировать payload и прочитать утверждения. Секретов в токен не кладут.

### Стандартные утверждения

| Утверждение | Смысл |
|---|---|
| `sub` | идентификатор пользователя |
| `exp` | срок действия (Unix-время в секундах) |
| `nbf` | не раньше этого момента |
| `iat` | когда выпущен |
| `iss` | кто выпустил |
| `aud` | для кого (какому API) |
| `jti` | уникальный идентификатор токена |

### Проверка на сервере

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = config["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = config["Jwt:Audience"],
        ValidateLifetime = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),
    });
```

Проверяются подпись, срок (`exp`, `nbf` — с допуском `ClockSkew`, по умолчанию 5 минут), издатель и аудитория. Ключ подписи — секрет: user secrets или хранилище секретов, не `appsettings.json`.

### Главный минус: токен нельзя отозвать

Сервер не хранит выданные JWT — он проверяет только подпись и срок. Пользователь вышел или его заблокировали, а украденный токен продолжает работать до `exp`. Поэтому:

- **access token живёт недолго** — 5–15 минут;
- для продления выдаётся **refresh token** — длинный случайный токен, который сервер **хранит** в базе и может отозвать. Клиент меняет его на новую пару токенов.

### Где хранить токен в браузере

`localStorage` доступен любому скрипту страницы — XSS украдёт токен. Cookie с `HttpOnly` от XSS защищена, но возвращает проблему CSRF. Для SPA часто используют схему **BFF** (backend for frontend): токены держит сервер, а браузер общается с ним через cookie.

### Пароли

Пароль хранят только в виде **медленного хеша с солью**: PBKDF2 (его использует `PasswordHasher` из ASP.NET Core Identity), bcrypt или Argon2. Соль — случайные байты на каждого пользователя: одинаковые пароли дают разные хеши. Быстрые хеши (MD5, SHA-256 за один проход) не годятся: видеокарта перебирает миллиарды вариантов в секунду.

:::level middle

### Ротация refresh token

При каждом обмене refresh token выдаётся **новый**, а старый помечается использованным. Если старый токен предъявили повторно — его украли: сервер отзывает всю цепочку токенов этой сессии.

### OAuth 2.0 и OpenID Connect

Вход «через Google» или корпоративный сервер входа (Keycloak, Entra ID) — это **OpenID Connect** поверх **OAuth 2.0**. Пароль вводится на стороне провайдера, а приложение получает токены. Свой выпуск JWT в коде — для простых случаев; в больших системах токены выдаёт отдельный сервер авторизации.

### Атака alg: none

Ранние библиотеки принимали токен с `"alg": "none"` без подписи. Современные библиотеки по умолчанию отвергают его, но проверяйте, что разрешены только ожидаемые алгоритмы, а ключ не берётся из самого токена.

```quiz
id: refresh-rotation
type: choice
prompt: "Сервер с ротацией refresh token получил токен, который уже был обменян раньше. Что это значит и что делать?"
options:
  - "Токен, скорее всего, украден: отозвать все токены этой сессии"
  - "Клиент просто повторил запрос — выдать новую пару"
  - "Ошибка часов — увеличить ClockSkew"
  - "Ничего, refresh token многоразовый"
answer: 0
explain: |
  При ротации каждый refresh token одноразовый. Повторное предъявление означает, что им пользуются двое — законный клиент и злоумышленник.
```

:::

```quiz
id: jwt-readable
type: choice
prompt: Можно ли положить в payload JWT номер паспорта пользователя, если токен подписан?
options:
  - "Нет: подпись защищает от изменения, но не от чтения — payload раскодирует любой"
  - "Да, подпись шифрует payload"
  - "Да, если токен живёт меньше часа"
  - "Да, base64url нельзя раскодировать без ключа"
answer: 0
explain: |
  Header и payload — просто base64url-кодированный JSON. Подпись лишь гарантирует, что их не меняли.
variants:
  - prompt: Злоумышленник раскодировал payload JWT, поменял role на Admin и закодировал обратно. Что будет с этим токеном на сервере?
    options:
      - "Сервер отклонит его: подпись не совпадёт с изменённым содержимым"
      - "Сервер примет его, payload ведь корректный"
      - "Сервер примет его, если exp ещё не наступил"
      - "Сервер не заметит, подпись проверяется только при входе"
    explain: |
      Подпись вычисляется от header и payload на ключе сервера. Без ключа злоумышленник не может пересчитать подпись для нового содержимого.
```

```quiz
id: jwt-revoke
type: choice
prompt: Почему access token делают короткоживущим (минуты), а не на месяц?
options:
  - "Сервер не хранит JWT и не может отозвать его досрочно — короткий срок ограничивает вред от кражи"
  - "Длинные токены не помещаются в заголовок"
  - "JWT с большим exp не проходит проверку подписи"
  - "Чтобы пользователь чаще вводил пароль"
answer: 0
explain: |
  Для продления без пароля используют refresh token, который сервер хранит и может отозвать.
variants:
  - prompt: Пользователя заблокировали, но у него остался действующий JWT со сроком ещё 10 минут. Что произойдёт без дополнительных мер?
    options:
      - "Токен будет приниматься до истечения exp: сервер проверяет только подпись и срок"
      - "Токен сразу перестанет работать"
      - "Сервер отзовёт токен при следующем запросе автоматически"
      - "Токен продлится ещё на 10 минут"
    explain: |
      JWT самодостаточен. Поэтому access token живёт недолго, а продление идёт через refresh token, который можно отозвать на сервере.
```

```quiz
id: password-hash
type: choice
prompt: Как правильно хранить пароли пользователей?
options:
  - "Медленный хеш с уникальной солью: PBKDF2, bcrypt или Argon2"
  - "SHA-256 от пароля"
  - "Зашифровать AES, ключ — в appsettings.json"
  - "Открытым текстом, но в закрытой таблице"
answer: 0
explain: |
  Быстрый хеш перебирается миллиардами вариантов в секунду, зашифрованный пароль раскрывается вместе с ключом. Медленный хеш с солью делает перебор дорогим, а одинаковые пароли — неузнаваемыми.
```

::::

::::practice

```quiz
id: jwt-parse-task
type: code
lang: csharp
prompt: |
  Допишите `Base64Url` и `JwtReader`. `Base64Url.Encode(text)` кодирует UTF-8 байты строки в base64url: обычный base64, где `+` → `-`, `/` → `_`, а `=` в конце удалены. `Base64Url.Decode(value)` выполняет обратное (не забудьте вернуть `=` до длины, кратной 4). `JwtReader.Read(token)` делит токен по точкам: если частей не 3 — `FormatException`; иначе возвращает `JwtParts` с раскодированными JSON-строками header и payload (подпись не проверяется).
starter: |
  using System.Text;

  public class JwtParts
  {
      public string Header { get; set; } = "";
      public string Payload { get; set; } = "";
  }

  public static class Base64Url
  {
      public static string Encode(string text)
      {
      }

      public static string Decode(string value)
      {
      }
  }

  public static class JwtReader
  {
      public static JwtParts Read(string token)
      {
      }
  }
tests: |
  Assert.Equal("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9", Base64Url.Encode("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"));
  Assert.Equal("YQ", Base64Url.Encode("a"));
  Assert.Equal("Pz8-", Base64Url.Encode("??>"));
  Assert.Equal("Pz8_", Base64Url.Encode("???"));
  Assert.Equal("a", Base64Url.Decode("YQ"));
  Assert.Equal("???", Base64Url.Decode("Pz8_"));
  Assert.Equal("??>", Base64Url.Decode("Pz8-"));
  Assert.Equal("Привет", Base64Url.Decode(Base64Url.Encode("Привет")));

  var parts = JwtReader.Read("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyfQ.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c");
  Assert.Equal("{\"alg\":\"HS256\",\"typ\":\"JWT\"}", parts.Header);
  Assert.Equal("{\"sub\":\"1234567890\",\"name\":\"John Doe\",\"iat\":1516239022}", parts.Payload);

  Assert.Throws<FormatException>(() => JwtReader.Read("abc.def"));
  Assert.Throws<FormatException>(() => JwtReader.Read("a.b.c.d"));
solution: |
  using System.Text;

  public class JwtParts
  {
      public string Header { get; set; } = "";
      public string Payload { get; set; } = "";
  }

  public static class Base64Url
  {
      public static string Encode(string text)
      {
          return Convert.ToBase64String(Encoding.UTF8.GetBytes(text))
              .TrimEnd('=')
              .Replace('+', '-')
              .Replace('/', '_');
      }

      public static string Decode(string value)
      {
          var s = value.Replace('-', '+').Replace('_', '/');
          s = s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');
          return Encoding.UTF8.GetString(Convert.FromBase64String(s));
      }
  }

  public static class JwtReader
  {
      public static JwtParts Read(string token)
      {
          var parts = token.Split('.');
          if (parts.Length != 3)
              throw new FormatException("JWT must have three parts.");
          return new JwtParts { Header = Base64Url.Decode(parts[0]), Payload = Base64Url.Decode(parts[1]) };
      }
  }
explain: |
  Раскодировать JWT может любой, ключ для этого не нужен: header и payload — просто base64url-кодированный JSON. Поэтому в токен не кладут секретов, а доверие к содержимому даёт только проверка подписи на сервере. base64url вместо обычного base64 нужен, чтобы токен без экранирования помещался в URL и заголовки.
variants:
  - prompt: |
      Допишите `BasicAuth.Parse` — разбор заголовка `Authorization` для схемы Basic. Значение имеет вид `Basic <base64(логин:пароль)>`: название схемы без учёта регистра, после него один пробел, затем обычный base64 от UTF-8 строки. Логин и пароль разделяет **первое** двоеточие (в пароле двоеточия допустимы, в логине — нет). Вернуть `Credentials` или `null`, если заголовка нет, схема другая, base64 некорректен или двоеточия нет.
    starter: |
      using System.Text;

      public class Credentials
      {
          public string User { get; set; } = "";
          public string Password { get; set; } = "";
      }

      public static class BasicAuth
      {
          public static Credentials? Parse(string? header)
          {
          }
      }
    tests: |
      var c = BasicAuth.Parse("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("anna:p:ss")));
      Assert.NotNull(c);
      Assert.Equal("anna", c!.User);
      Assert.Equal("p:ss", c.Password);

      var lower = BasicAuth.Parse("basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("bob:")));
      Assert.Equal("bob", lower!.User);
      Assert.Equal("", lower.Password);

      Assert.Null(BasicAuth.Parse(null));
      Assert.Null(BasicAuth.Parse("Bearer abc.def.ghi"));
      Assert.Null(BasicAuth.Parse("Basic !!!not-base64"));
      Assert.Null(BasicAuth.Parse("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("nocolon"))));
      Assert.Null(BasicAuth.Parse("Basic"));
    solution: |
      using System.Text;

      public class Credentials
      {
          public string User { get; set; } = "";
          public string Password { get; set; } = "";
      }

      public static class BasicAuth
      {
          public static Credentials? Parse(string? header)
          {
              const string prefix = "Basic ";
              if (header is null || !header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                  return null;

              string decoded;
              try
              {
                  decoded = Encoding.UTF8.GetString(Convert.FromBase64String(header.Substring(prefix.Length)));
              }
              catch (FormatException)
              {
                  return null;
              }

              int colon = decoded.IndexOf(':');
              if (colon < 0)
                  return null;
              return new Credentials { User = decoded.Substring(0, colon), Password = decoded.Substring(colon + 1) };
          }
      }
    explain: |
      Basic-аутентификация передаёт пароль просто закодированным, не зашифрованным: любой, кто видит запрос, раскодирует его за секунду. Поэтому она допустима только поверх HTTPS — как и любые токены.
```

```quiz
id: claims-task
type: code
lang: csharp
prompt: |
  Допишите `TokenValidator.Validate` — проверку утверждений уже подписанного токена. `claims` — утверждения payload (строки); `exp` и `nbf` — Unix-время в секундах (`DateTimeOffset.FromUnixTimeSeconds`). Проверки по порядку, вернуть первую ошибку или `null`: нет `exp` → `"Missing exp."`; `now` позже `exp + skew` → `"Token expired."`; есть `nbf` и `now` раньше `nbf - skew` → `"Token not yet valid."`; `iss` не равен `settings.Issuer` (или отсутствует) → `"Invalid issuer."`; `aud` не равен `settings.Audience` (или отсутствует) → `"Invalid audience."`. Сравнение строк — точное.
starter: |
  public class ValidationSettings
  {
      public string Issuer { get; set; } = "";
      public string Audience { get; set; } = "";
      public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(5);
  }

  public static class TokenValidator
  {
      public static string? Validate(Dictionary<string, string> claims, DateTimeOffset now, ValidationSettings settings)
      {
      }
  }
tests: |
  var s = new ValidationSettings { Issuer = "shop", Audience = "shop-api" };
  var issued = DateTimeOffset.FromUnixTimeSeconds(1765360000);
  string Unix(DateTimeOffset t) => t.ToUnixTimeSeconds().ToString();
  Dictionary<string, string> Token() => new()
  {
      ["sub"] = "42",
      ["iss"] = "shop",
      ["aud"] = "shop-api",
      ["nbf"] = Unix(issued),
      ["exp"] = Unix(issued.AddMinutes(15)),
  };

  Assert.Null(TokenValidator.Validate(Token(), issued.AddMinutes(1), s));
  Assert.Null(TokenValidator.Validate(Token(), issued.AddMinutes(19), s));
  Assert.Equal("Token expired.", TokenValidator.Validate(Token(), issued.AddMinutes(21), s));
  Assert.Null(TokenValidator.Validate(Token(), issued.AddMinutes(-4), s));
  Assert.Equal("Token not yet valid.", TokenValidator.Validate(Token(), issued.AddMinutes(-6), s));

  var noExp = Token();
  noExp.Remove("exp");
  Assert.Equal("Missing exp.", TokenValidator.Validate(noExp, issued, s));

  var otherIss = Token();
  otherIss["iss"] = "evil";
  Assert.Equal("Invalid issuer.", TokenValidator.Validate(otherIss, issued, s));

  var noAud = Token();
  noAud.Remove("aud");
  Assert.Equal("Invalid audience.", TokenValidator.Validate(noAud, issued, s));

  var strict = new ValidationSettings { Issuer = "shop", Audience = "shop-api", ClockSkew = TimeSpan.Zero };
  Assert.Equal("Token expired.", TokenValidator.Validate(Token(), issued.AddMinutes(15).AddSeconds(1), strict));

  var expiredAndWrong = Token();
  expiredAndWrong["iss"] = "evil";
  Assert.Equal("Token expired.", TokenValidator.Validate(expiredAndWrong, issued.AddHours(1), s));
solution: |
  public class ValidationSettings
  {
      public string Issuer { get; set; } = "";
      public string Audience { get; set; } = "";
      public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(5);
  }

  public static class TokenValidator
  {
      public static string? Validate(Dictionary<string, string> claims, DateTimeOffset now, ValidationSettings settings)
      {
          if (!claims.TryGetValue("exp", out var exp))
              return "Missing exp.";
          if (now > DateTimeOffset.FromUnixTimeSeconds(long.Parse(exp)) + settings.ClockSkew)
              return "Token expired.";
          if (claims.TryGetValue("nbf", out var nbf) && now < DateTimeOffset.FromUnixTimeSeconds(long.Parse(nbf)) - settings.ClockSkew)
              return "Token not yet valid.";
          if (!claims.TryGetValue("iss", out var iss) || iss != settings.Issuer)
              return "Invalid issuer.";
          if (!claims.TryGetValue("aud", out var aud) || aud != settings.Audience)
              return "Invalid audience.";
          return null;
      }
  }
explain: |
  `ClockSkew` прощает расхождение часов между сервером, выпустившим токен, и сервером, который его проверяет. Поэтому токен «живёт» на 5 минут дольше `exp` — это стоит помнить, выбирая короткий срок. Проверка `iss` и `aud` не даёт принять токен, выпущенный другим сервером или для другого API.
variants:
  - prompt: |
      Допишите `CookieSession.Check` — модель скользящего срока cookie-сессии. У билета (`Ticket`) есть `IssuedUtc` и `ExpiresUtc`. Если `now >= ExpiresUtc` — вернуть `"expired"`. Если `sliding` и прошло больше половины срока (время с выдачи больше оставшегося времени) — продлить: `IssuedUtc = now`, `ExpiresUtc = now + expire`, вернуть `"renewed"`. Иначе — `"valid"`, билет не меняется.
    starter: |
      public class Ticket
      {
          public DateTimeOffset IssuedUtc { get; set; }
          public DateTimeOffset ExpiresUtc { get; set; }
      }

      public static class CookieSession
      {
          public static string Check(Ticket ticket, DateTimeOffset now, TimeSpan expire, bool sliding)
          {
          }
      }
    tests: |
      var start = new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);
      var expire = TimeSpan.FromHours(8);
      Ticket New() => new() { IssuedUtc = start, ExpiresUtc = start + expire };

      var t1 = New();
      Assert.Equal("valid", CookieSession.Check(t1, start.AddHours(3), expire, true));
      Assert.Equal(start, t1.IssuedUtc);

      var t2 = New();
      Assert.Equal("renewed", CookieSession.Check(t2, start.AddHours(5), expire, true));
      Assert.Equal(start.AddHours(5), t2.IssuedUtc);
      Assert.Equal(start.AddHours(13), t2.ExpiresUtc);

      var t3 = New();
      Assert.Equal("valid", CookieSession.Check(t3, start.AddHours(5), expire, false));
      Assert.Equal(start + expire, t3.ExpiresUtc);

      var t4 = New();
      Assert.Equal("expired", CookieSession.Check(t4, start.AddHours(8), expire, true));
      Assert.Equal("valid", CookieSession.Check(New(), start.AddHours(4), expire, true));
    solution: |
      public class Ticket
      {
          public DateTimeOffset IssuedUtc { get; set; }
          public DateTimeOffset ExpiresUtc { get; set; }
      }

      public static class CookieSession
      {
          public static string Check(Ticket ticket, DateTimeOffset now, TimeSpan expire, bool sliding)
          {
              if (now >= ticket.ExpiresUtc)
                  return "expired";

              var elapsed = now - ticket.IssuedUtc;
              var remaining = ticket.ExpiresUtc - now;
              if (sliding && remaining < elapsed)
              {
                  ticket.IssuedUtc = now;
                  ticket.ExpiresUtc = now + expire;
                  return "renewed";
              }
              return "valid";
          }
      }
    explain: |
      Так работает `SlidingExpiration` у cookie-схемы: активный пользователь не вылетает из системы, а неактивный — вылетает по сроку. Продление не на каждом запросе, а после половины срока, экономит перевыпуск cookie.
```

::::

::::traps

- **Аутентификация — «кто», авторизация — «можно ли»**: 401 — не знаем кто, 403 — знаем, но нельзя.
- **`UseAuthentication` перед `UseAuthorization`**, оба — после `UseRouting`.
- **Cookie прикладываются автоматически → CSRF**; HttpOnly, Secure, SameSite, antiforgery.
- **JWT подписан, но не зашифрован**: никаких секретов в payload.
- **JWT нельзя отозвать**: короткий access token + отзываемый refresh token.
- **Ключ подписи — секрет**, не в репозитории.
- **`ClockSkew` по умолчанию 5 минут**: токен работает чуть дольше `exp`.
- **Пароли — только медленный хеш с солью.**

::::

::::summary

```quiz
id: authentication-recall
type: recall
prompt: Как устроена аутентификация в ASP.NET Core через cookie и JWT?
answer: |
  **Аутентификация** — кто ты, **авторизация** — что можно. Личность — `ClaimsPrincipal` (`HttpContext.User`) из `ClaimsIdentity` с claims. Схемы (`Cookies`, `Bearer`) регистрируются `AddAuthentication().AddCookie()/AddJwtBearer()`; конвейер: `UseRouting` → `UseAuthentication` → `UseAuthorization` → конечные точки. Отказ: Challenge (401 / редирект на вход), Forbid (403).
  **Cookie:** `SignInAsync` → утверждения шифруются Data Protection в cookie (ключи общие для всех экземпляров); HttpOnly, Secure, SameSite=Lax; CSRF → antiforgery; `ExpireTimeSpan` (14 дней), `SlidingExpiration`.
  **JWT:** `header.payload.signature`, base64url, подпись HS256/RS256; не зашифрован. `sub`, `exp`, `nbf`, `iat`, `iss`, `aud`, `jti`. Проверка подписи, срока (`ClockSkew` 5 мин), издателя, аудитории. Заголовок `Authorization: Bearer`. Не отзывается → короткий access + хранимый refresh. В браузере: localStorage уязвим к XSS, BFF.
  **Пароли:** PBKDF2/bcrypt/Argon2 с солью, не MD5/SHA-256.
  **Middle:** ротация refresh token с обнаружением повторного использования; OAuth 2.0 / OpenID Connect; `alg: none`.
```

::::

::::test

```quiz
id: test-anonymous-user
type: choice
part: "Аутентификация и схемы"
prompt: Чему равен HttpContext.User для запроса без cookie и токена?
options:
  - "Пустому ClaimsPrincipal, у которого Identity.IsAuthenticated == false"
  - "null"
  - "Пользователю по умолчанию с ролью Guest"
  - "Будет исключение при обращении"
answer: 0
explain: |
  `User` всегда есть. Проверять нужно `IsAuthenticated`, а не `null`.
```

```quiz
id: test-claim
type: choice
part: "Аутентификация и схемы"
prompt: Что такое claim?
options:
  - "Утверждение о пользователе вида «тип → значение»: идентификатор, имя, роль"
  - "Зашифрованный пароль"
  - "Название схемы аутентификации"
  - "HTTP-заголовок с токеном"
answer: 0
explain: |
  Из утверждений собирается `ClaimsIdentity`, а из identity — `ClaimsPrincipal`.
```

```quiz
id: test-use-auth
type: choice
part: "Аутентификация и схемы"
prompt: Что делает app.UseAuthentication()?
options:
  - "Читает cookie или токен запроса, проверяет их и заполняет HttpContext.User"
  - "Отклоняет запросы без токена кодом 401"
  - "Проверяет атрибуты [Authorize]"
  - "Показывает страницу входа"
answer: 0
explain: |
  Запросы без доказательства он пропускает с анонимным `User`. Отказ в доступе — работа авторизации.
```

```quiz
id: test-cookie-redirect
type: choice
part: "Аутентификация и схемы"
prompt: Неаутентифицированный пользователь открыл закрытую страницу сайта с cookie-схемой. Что произойдёт по умолчанию?
options:
  - "Перенаправление на страницу входа (LoginPath)"
  - "401 с пустым телом"
  - "403"
  - "500"
answer: 0
explain: |
  Cookie-схема отвечает на Challenge перенаправлением, JWT-схема — кодом 401.
```

```quiz
id: test-data-protection
type: choice
part: "Cookie"
prompt: Приложение с cookie-аутентификацией запустили в трёх экземплярах за балансировщиком, и пользователей «выкидывает» при переходе между страницами. В чём вероятная причина?
options:
  - "У экземпляров разные ключи Data Protection: cookie одного не расшифровывается другим"
  - "Cookie не поддерживают балансировщики"
  - "SlidingExpiration выключен"
  - "Нужно включить HttpOnly"
answer: 0
explain: |
  Ключи шифрования cookie нужно хранить в общем месте (база, Redis, хранилище), чтобы все экземпляры их разделяли.
```

```quiz
id: test-samesite
type: choice
part: "Cookie"
prompt: Что даёт cookie атрибут SameSite=Lax?
options:
  - "Браузер не отправляет её с POST-запросами, инициированными с чужих сайтов"
  - "Cookie шифруется"
  - "Cookie недоступна JavaScript"
  - "Cookie отправляется только по HTTPS"
answer: 0
explain: |
  Это защита от CSRF. Недоступность для JavaScript — `HttpOnly`, только HTTPS — `Secure`.
```

```quiz
id: test-antiforgery
type: choice
part: "Cookie"
prompt: Как защитить форму на сайте с cookie-аутентификацией от CSRF?
options:
  - "Antiforgery-токен в скрытом поле формы, который сервер сверяет при отправке"
  - "Перейти с POST на GET"
  - "Увеличить срок cookie"
  - "Логировать все POST-запросы"
answer: 0
explain: |
  Чужая страница не знает значения токена, поэтому поддельный запрос его не содержит. GET для изменения данных, наоборот, делает атаку проще.
```

```quiz
id: test-jwt-parts
type: choice
part: "JWT"
prompt: Из каких частей состоит JWT?
options:
  - "header.payload.signature — две части base64url-кодированного JSON и подпись"
  - "login.password.salt"
  - "Одна зашифрованная строка"
  - "header и body, как HTTP-запрос"
answer: 0
explain: |
  Части разделены точками. Подпись вычисляется от `header.payload`.
```

```quiz
id: test-exp
type: choice
part: "JWT"
prompt: Что означает утверждение exp в JWT?
options:
  - "Момент, после которого токен недействителен (Unix-время в секундах)"
  - "Опыт пользователя"
  - "Идентификатор пользователя"
  - "Кто выпустил токен"
answer: 0
explain: |
  Идентификатор — `sub`, издатель — `iss`.
```

```quiz
id: test-aud
type: choice
part: "JWT"
prompt: Зачем API проверяет утверждение aud?
options:
  - "Чтобы не принимать токен, выпущенный для другого API того же издателя"
  - "Чтобы узнать язык пользователя"
  - "Чтобы проверить срок действия"
  - "Это необязательное поле без смысла"
answer: 0
explain: |
  Один сервер авторизации выдаёт токены разным API. Токен для сервиса уведомлений не должен открывать платёжный API.
```

```quiz
id: test-bearer
type: choice
part: "JWT"
prompt: Как клиент передаёт JWT в запросе к API?
options:
  - "Заголовком Authorization: Bearer <токен>"
  - "В query string ?password=..."
  - "В теле каждого запроса полем login"
  - "Заголовком X-User-Name"
answer: 0
explain: |
  Это стандартный способ. Токены в адресе попадают в логи и историю браузера.
```

```quiz
id: test-salt
type: choice
part: "JWT"
prompt: Зачем к паролю перед хешированием добавляют соль — случайные байты на каждого пользователя?
options:
  - "Одинаковые пароли дают разные хеши, и заранее посчитанные таблицы хешей бесполезны"
  - "Чтобы хеш можно было расшифровать обратно"
  - "Чтобы пароль стал короче"
  - "Соль ускоряет проверку пароля"
answer: 0
explain: |
  Без соли у всех, кто выбрал пароль 123456, был бы один и тот же хеш.
```

```quiz
id: test-refresh
type: choice
part: "JWT"
level: middle
prompt: Чем refresh token принципиально отличается от access token в типичной схеме?
options:
  - "Он хранится на сервере, живёт долго и может быть отозван; им получают новую пару токенов"
  - "Он прикладывается к каждому запросу к API"
  - "Он содержит роли пользователя"
  - "Ничем, это одно и то же"
answer: 0
explain: |
  Access token — короткий и не отзываемый, для запросов к API. Refresh token — для продления, и сервер контролирует его жизнь.
```

```quiz
id: test-oidc
type: choice
part: "JWT"
level: middle
prompt: Что используется, когда пользователь входит в приложение «через Google»?
options:
  - "OpenID Connect поверх OAuth 2.0: пароль вводится у провайдера, приложение получает токены"
  - "Basic-аутентификация с паролем от Google"
  - "Cookie Google, прочитанная приложением"
  - "Приложение хранит пароль от Google в своей базе"
answer: 0
explain: |
  Приложение никогда не видит пароль: провайдер аутентифицирует пользователя и выдаёт токены.
```

::::
