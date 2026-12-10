---
id: aspnet.infra.config
title: Конфигурация и Options
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 1
requires: [aspnet.basics.host-di]
quickCheck: [config-override, env-var-key, options-kinds, secrets-where]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-hardcode
type: choice
prompt: Строка подключения к базе записана прямо в коде сервиса. Чем это плохо?
options:
  - "Для другой базы (тестовой, production) придётся менять и пересобирать код, а пароль попадёт в репозиторий"
  - "Ничем, так быстрее работает"
  - "Компилятор запрещает строки длиннее 100 символов"
  - "Строки в коде нельзя прочитать во время работы"
answer: 0
explain: |
  Настройки, которые различаются между окружениями, и секреты выносят из кода. Код один, а значения подставляются при запуске.
```

::::

::::part Источники конфигурации

### Проблема

На ноутбуке разработчика приложение ходит в локальную базу, на тестовом стенде — в тестовую, в production — в боевую. Код везде один, а адреса, пароли, лимиты разные. Нужен механизм, который собирает настройки из разных мест и отдаёт их коду единообразно.

### Конфигурация — словарь «ключ → строка»

В ASP.NET Core вся конфигурация — это плоский набор пар «ключ → строковое значение». Вложенность выражается двоеточием:

```json
{
  "ConnectionStrings": { "Default": "Host=localhost;Database=shop" },
  "Smtp": { "Host": "smtp.local", "Port": 587 },
  "Servers": [ "a.local", "b.local" ]
}
```

превращается в ключи:

```
ConnectionStrings:Default = Host=localhost;Database=shop
Smtp:Host = smtp.local
Smtp:Port = 587
Servers:0 = a.local
Servers:1 = b.local
```

Ключи **не зависят от регистра**: `smtp:host` и `Smtp:Host` — один ключ. Числа тоже хранятся строками и преобразуются при чтении.

```csharp
string? cs = builder.Configuration.GetConnectionString("Default");  // ConnectionStrings:Default
int port = builder.Configuration.GetValue<int>("Smtp:Port", 25);    // 25, если ключа нет
string? host = builder.Configuration["Smtp:Host"];
```

### Слои: кто кого перекрывает

`WebApplication.CreateBuilder` подключает **поставщиков** (providers) в таком порядке:

1. `appsettings.json` — общие настройки;
2. `appsettings.{Environment}.json` — например, `appsettings.Development.json`;
3. **user secrets** — только в окружении Development;
4. **переменные окружения**;
5. **аргументы командной строки**.

Каждый следующий слой **перекрывает** одинаковые ключи предыдущих. Ключ, которого нет в верхнем слое, берётся из нижнего. Так `appsettings.json` задаёт значения по умолчанию, а сервер переопределяет только нужное переменными окружения.

### Переменные окружения

В имени переменной окружения двоеточие не везде допустимо, поэтому уровни разделяют **двумя подчёркиваниями**:

```
Smtp__Host=smtp.prod          →  Smtp:Host
ConnectionStrings__Default=…  →  ConnectionStrings:Default
```

Так настраивают приложение в Docker и Kubernetes: один образ, разные переменные.

```quiz
id: config-override
type: choice
prompt: "В appsettings.json задано \"Smtp\": { \"Port\": 25 }, в appsettings.Production.json — \"Port\": 587, а на сервере есть переменная окружения Smtp__Port=2525. Приложение запущено в Production без аргументов командной строки. Какое значение получит Smtp:Port?"
options:
  - "2525"
  - "587"
  - "25"
  - "Ошибка: ключ задан трижды"
answer: 0
explain: |
  Переменные окружения подключаются после файлов appsettings и перекрывают их значения.
variants:
  - prompt: "В appsettings.json задано \"Smtp\": { \"Port\": 25 }, в appsettings.Production.json — \"Port\": 587, переменной окружения Smtp__Port нет. Приложение запущено в Production. Какое значение получит Smtp:Port?"
    options:
      - "587"
      - "25"
      - "2525"
      - "Ошибка: ключ задан дважды"
    explain: |
      Файл окружения подключается после общего и перекрывает его значения.
```

```quiz
id: env-var-key
type: input
prompt: Как назвать переменную окружения, чтобы она задала ключ конфигурации Jwt:Issuer?
answer: Jwt__Issuer
explain: |
  Уровни вложенности в переменных окружения разделяют двумя подчёркиваниями: двоеточие допустимо не во всех системах.
variants:
  - prompt: Как назвать переменную окружения, чтобы она задала ключ конфигурации Logging:LogLevel:Default?
    answer: Logging__LogLevel__Default
```

::::

::::part Options

### Проблема

Читать строки по ключам в каждом сервисе неудобно: опечатка в ключе даёт `null`, а `int.Parse` разбросан по коду. Хочется получить настройки одним типизированным объектом.

### Привязка секции к классу

```csharp
public class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 25;
    public bool UseSsl { get; set; }
}

builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
```

Привязка заполняет свойства по именам ключей секции (без учёта регистра) и преобразует строки в типы свойств. Свойство без ключа сохраняет значение по умолчанию.

Сервис просит не конфигурацию, а свои настройки:

```csharp
public class EmailSender(IOptions<SmtpOptions> options)
{
    private readonly SmtpOptions _smtp = options.Value;
}
```

### IOptions, IOptionsSnapshot, IOptionsMonitor

| Интерфейс | Время жизни | Перечитывает изменения |
|---|---|---|
| `IOptions<T>` | singleton | нет: значение вычисляется один раз |
| `IOptionsSnapshot<T>` | scoped | да, на каждый запрос новое значение |
| `IOptionsMonitor<T>` | singleton | да: `CurrentValue` всегда свежий, `OnChange` — подписка |

`appsettings.json` по умолчанию отслеживается: поменяли файл на сервере — `IOptionsSnapshot` и `IOptionsMonitor` увидят новое значение без перезапуска. `IOptions` останется со старым.

`IOptionsSnapshot` — scoped, поэтому его нельзя внедрить в singleton (захваченная зависимость). Singleton, которому нужны свежие настройки, берёт `IOptionsMonitor`.

### Проверка при старте

Ошибку в настройках лучше увидеть при запуске, а не через час, когда впервые понадобится отправить письмо:

```csharp
builder.Services.AddOptions<SmtpOptions>()
    .BindConfiguration("Smtp")
    .ValidateDataAnnotations()  // [Required], [Range] на свойствах
    .Validate(o => o.Port != 0, "Port is required.")
    .ValidateOnStart();         // проверить при запуске приложения
```

Без `ValidateOnStart` проверка срабатывает при первом обращении к `Value` — с исключением `OptionsValidationException` посреди запроса.

```quiz
id: options-kinds
type: choice
prompt: Singleton-сервису нужны настройки, которые могут поменяться в appsettings.json без перезапуска. Что внедрить?
options:
  - "IOptionsMonitor<T> и читать CurrentValue"
  - "IOptions<T>"
  - "IOptionsSnapshot<T>"
  - "Сам класс настроек T"
answer: 0
explain: |
  `IOptions` вычисляет значение один раз. `IOptionsSnapshot` — scoped, в singleton его внедрять нельзя. `IOptionsMonitor` — singleton с актуальным `CurrentValue`.
variants:
  - prompt: Обработчику HTTP-запроса нужны настройки, которые на протяжении одного запроса не меняются, но подхватывают правки appsettings.json между запросами. Что внедрить?
    options:
      - "IOptionsSnapshot<T>"
      - "IOptions<T>"
      - "Ничего: настройки нельзя менять без перезапуска"
      - "IConfiguration и парсить строки"
    explain: |
      `IOptionsSnapshot` — scoped: значение вычисляется заново для каждого запроса и не меняется внутри него.
```

```quiz
id: validate-on-start
type: choice
prompt: Зачем при регистрации настроек вызывают ValidateOnStart()?
options:
  - "Чтобы приложение не запустилось с неверными настройками, а не упало позже на первом обращении к ним"
  - "Чтобы настройки перечитывались при каждом запросе"
  - "Чтобы зашифровать настройки"
  - "Чтобы настройки можно было менять из кода"
answer: 0
explain: |
  Без него проверка выполняется лениво, при первом чтении `Value`, — ошибка всплывёт посреди работы.
```

::::

::::part Секреты

### Чего нельзя делать

Пароли, ключи API, ключ подписи JWT **нельзя** класть в `appsettings.json`, который лежит в репозитории: его видят все, у кого есть доступ к коду, и он остаётся в истории git навсегда, даже если потом удалить строку.

### Где хранить

- **Разработка — user secrets.** Команда `dotnet user-secrets set "Jwt:Key" "…"` кладёт значение в файл в профиле пользователя, вне папки проекта. Подключаются только в окружении Development.
- **Сервер — переменные окружения** или секреты оркестратора (Kubernetes Secrets, секреты CI).
- **Облако — хранилище секретов** (Azure Key Vault, AWS Secrets Manager, HashiCorp Vault): подключается как ещё один поставщик конфигурации.

Код от этого не меняется: он читает `Jwt:Key` из конфигурации, а откуда значение пришло — дело поставщиков.

### Секрет попал в репозиторий

Удалить коммит недостаточно: копии уже могли разойтись. Секрет считается скомпрометированным — его **меняют** (выпускают новый ключ, меняют пароль), а старый отзывают.

:::level middle

### Именованные настройки

Если нужно несколько наборов одного типа (два почтовых сервера), регистрируют именованные настройки:

```csharp
builder.Services.Configure<SmtpOptions>("Marketing", config.GetSection("Smtp:Marketing"));
builder.Services.Configure<SmtpOptions>("Alerts", config.GetSection("Smtp:Alerts"));

// в сервисе
var alerts = monitor.Get("Alerts");  // IOptionsMonitor<SmtpOptions> или IOptionsSnapshot
```

### Пост-настройка и подписка на изменения

`PostConfigure<T>` выполняется после всех `Configure` — удобно для значений, вычисляемых из других. `IOptionsMonitor.OnChange(listener)` возвращает `IDisposable`: подписку нужно освободить, иначе обработчик будет вызываться и держать объект в памяти.

```quiz
id: named-options
type: choice
prompt: Как получить именованный набор настроек "Alerts" типа SmtpOptions?
options:
  - "Через IOptionsMonitor<SmtpOptions>.Get(\"Alerts\") или IOptionsSnapshot<SmtpOptions>.Get(\"Alerts\")"
  - "Через IOptions<SmtpOptions>.Value[\"Alerts\"]"
  - "Именованных настроек не бывает"
  - "Через new SmtpOptions(\"Alerts\")"
answer: 0
explain: |
  `IOptions<T>` отдаёт только набор без имени, а именованные достаются методом `Get(name)` у монитора или снимка.
```

:::

```quiz
id: secrets-where
type: choice
prompt: Где разработчику хранить ключ стороннего API на своей машине при разработке?
options:
  - "В user secrets — файл в профиле пользователя вне папки проекта"
  - "В appsettings.json, но не говорить коллегам"
  - "В комментарии в Program.cs"
  - "В appsettings.Development.json в репозитории"
answer: 0
explain: |
  User secrets лежат вне репозитория и подключаются только в Development. Всё, что в репозитории, — уже не секрет.
variants:
  - prompt: Разработчик случайно закоммитил и запушил пароль от базы, а потом удалил его следующим коммитом. Что нужно сделать?
    options:
      - "Сменить пароль: старый считается скомпрометированным"
      - "Ничего, следующий коммит его удалил"
      - "Переименовать репозиторий"
      - "Попросить коллег не смотреть историю"
    explain: |
      Пароль остался в истории и мог разойтись по копиям репозитория. Единственная надёжная мера — заменить секрет.
```

::::

::::practice

```quiz
id: layers-task
type: code
lang: csharp
prompt: |
  Допишите `LayeredConfig` — модель конфигурации из слоёв. `AddLayer(values)` добавляет слой поверх предыдущих. `AddEnvironment(env, prefix)` добавляет слой из переменных окружения: берутся только переменные, чьё имя начинается с `prefix` (с учётом регистра), префикс отрезается, а `__` заменяется на `:`. Индексатор `this[key]` возвращает значение из самого верхнего слоя, где ключ есть, или `null`; ключи сравниваются без учёта регистра.
starter: |
  public class LayeredConfig
  {
      public void AddLayer(Dictionary<string, string> values)
      {
      }

      public void AddEnvironment(Dictionary<string, string> env, string prefix)
      {
      }

      public string? this[string key]
      {
          get
          {
          }
      }
  }
tests: |
  var config = new LayeredConfig();
  config.AddLayer(new Dictionary<string, string> { ["Smtp:Host"] = "localhost", ["Smtp:Port"] = "25", ["Name"] = "Shop" });
  config.AddLayer(new Dictionary<string, string> { ["smtp:port"] = "587" });
  Assert.Equal("587", config["Smtp:Port"]);
  Assert.Equal("localhost", config["SMTP:HOST"]);
  Assert.Null(config["Smtp:User"]);

  config.AddEnvironment(new Dictionary<string, string>
  {
      ["APP_Smtp__Port"] = "2525",
      ["APP_ConnectionStrings__Default"] = "Host=db",
      ["PATH"] = "/usr/bin",
      ["app_Name"] = "Ignored",
  }, "APP_");
  Assert.Equal("2525", config["Smtp:Port"]);
  Assert.Equal("Host=db", config["ConnectionStrings:Default"]);
  Assert.Equal("Shop", config["Name"]);
  Assert.Null(config["PATH"]);

  config.AddLayer(new Dictionary<string, string> { ["Smtp:Port"] = "465" });
  Assert.Equal("465", config["smtp:PORT"]);
solution: |
  public class LayeredConfig
  {
      private readonly List<Dictionary<string, string>> _layers = new();

      public void AddLayer(Dictionary<string, string> values)
      {
          _layers.Add(new Dictionary<string, string>(values, StringComparer.OrdinalIgnoreCase));
      }

      public void AddEnvironment(Dictionary<string, string> env, string prefix)
      {
          var layer = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
          foreach (var (name, value) in env)
          {
              if (name.StartsWith(prefix, StringComparison.Ordinal))
                  layer[name.Substring(prefix.Length).Replace("__", ":")] = value;
          }
          _layers.Add(layer);
      }

      public string? this[string key]
      {
          get
          {
              for (int i = _layers.Count - 1; i >= 0; i--)
              {
                  if (_layers[i].TryGetValue(key, out var value))
                      return value;
              }
              return null;
          }
      }
  }
explain: |
  Так устроена `IConfiguration`: поставщики опрашиваются от последнего к первому, и побеждает первый, у кого ключ нашёлся. Поэтому переменная окружения перекрывает `appsettings.json`, а ключ, которого в верхних слоях нет, приходит снизу.
variants:
  - prompt: |
      Допишите `JsonFlattener.Flatten`: он превращает вложенную структуру, как из JSON, в плоские ключи конфигурации. Значение — `string`, `Dictionary<string, object>` (объект) или `List<object>` (массив). Уровни соединяются двоеточием, элементы массива получают ключи-индексы `0`, `1`, … Результат — словарь без учёта регистра ключей.
    starter: |
      public static class JsonFlattener
      {
          public static Dictionary<string, string> Flatten(Dictionary<string, object> root)
          {
          }
      }
    tests: |
      var root = new Dictionary<string, object>
      {
          ["Name"] = "Shop",
          ["Smtp"] = new Dictionary<string, object> { ["Host"] = "smtp.local", ["Port"] = "587" },
          ["Servers"] = new List<object> { "a.local", "b.local" },
          ["Jwt"] = new Dictionary<string, object>
          {
              ["Audiences"] = new List<object>
              {
                  new Dictionary<string, object> { ["Name"] = "web" },
                  new Dictionary<string, object> { ["Name"] = "mobile" },
              },
          },
      };
      var flat = JsonFlattener.Flatten(root);
      Assert.Equal(7, flat.Count);
      Assert.Equal("Shop", flat["Name"]);
      Assert.Equal("smtp.local", flat["Smtp:Host"]);
      Assert.Equal("587", flat["smtp:port"]);
      Assert.Equal("b.local", flat["Servers:1"]);
      Assert.Equal("mobile", flat["Jwt:Audiences:1:Name"]);
      Assert.Equal(0, JsonFlattener.Flatten(new Dictionary<string, object>()).Count);
    solution: |
      public static class JsonFlattener
      {
          public static Dictionary<string, string> Flatten(Dictionary<string, object> root)
          {
              var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
              foreach (var (key, value) in root)
                  Visit(key, value, result);
              return result;
          }

          private static void Visit(string path, object value, Dictionary<string, string> result)
          {
              switch (value)
              {
                  case string s:
                      result[path] = s;
                      break;
                  case Dictionary<string, object> obj:
                      foreach (var (key, child) in obj)
                          Visit(path + ":" + key, child, result);
                      break;
                  case List<object> list:
                      for (int i = 0; i < list.Count; i++)
                          Visit(path + ":" + i, list[i], result);
                      break;
              }
          }
      }
    explain: |
      Так поставщик JSON превращает файл `appsettings.json` в ключи: объекты дают уровни через двоеточие, массивы — числовые индексы. Поэтому массив из конфигурации можно перекрыть переменной окружения `Servers__1`.
```

```quiz
id: bind-options-task
type: code
lang: csharp
prompt: |
  Допишите `OptionsBinder.BindSmtp`: он заполняет `SmtpOptions` из плоской конфигурации (ключи без учёта регистра), беря ключи секции `section` (`"<section>:Host"` и т. д.). `Host` — строка; `Port` — целое; `UseSsl` — `bool` (`bool.TryParse`); `Timeout` — `TimeSpan` в формате `hh:mm:ss` (`TimeSpan.TryParse` с `CultureInfo.InvariantCulture`). Нет ключа — остаётся значение по умолчанию. Не разобралось — в `errors` сообщение `"Failed to convert '<значение>' to <Тип> for Smtp:<Свойство>."` с типом `Int32`, `Boolean` или `TimeSpan` и именем секции из параметра. После привязки проверка: пустой `Host` → `"Host is required."`, `Port` вне 1–65535 → `"Port must be between 1 and 65535."`.
starter: |
  using System.Globalization;

  public class SmtpOptions
  {
      public string Host { get; set; } = "";
      public int Port { get; set; } = 25;
      public bool UseSsl { get; set; }
      public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
  }

  public static class OptionsBinder
  {
      public static SmtpOptions BindSmtp(Dictionary<string, string> config, string section, List<string> errors)
      {
      }
  }
tests: |
  var config = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
  {
      ["Smtp:Host"] = "smtp.local",
      ["smtp:port"] = "587",
      ["Smtp:UseSsl"] = "true",
      ["Smtp:Timeout"] = "00:01:30",
  };
  var errors = new List<string>();
  var o = OptionsBinder.BindSmtp(config, "Smtp", errors);
  Assert.Equal("smtp.local", o.Host);
  Assert.Equal(587, o.Port);
  Assert.True(o.UseSsl);
  Assert.Equal(TimeSpan.FromSeconds(90), o.Timeout);
  Assert.Equal(0, errors.Count);

  var defaults = OptionsBinder.BindSmtp(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Mail:Host"] = "m" }, "Mail", new List<string>());
  Assert.Equal(25, defaults.Port);
  Assert.False(defaults.UseSsl);
  Assert.Equal(TimeSpan.FromSeconds(30), defaults.Timeout);

  var bad = new List<string>();
  OptionsBinder.BindSmtp(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
  {
      ["Smtp:Port"] = "abc",
      ["Smtp:UseSsl"] = "yes",
      ["Smtp:Timeout"] = "soon",
  }, "Smtp", bad);
  Assert.Equal(new List<string>
  {
      "Failed to convert 'abc' to Int32 for Smtp:Port.",
      "Failed to convert 'yes' to Boolean for Smtp:UseSsl.",
      "Failed to convert 'soon' to TimeSpan for Smtp:Timeout.",
      "Host is required.",
  }, bad);

  var range = new List<string>();
  OptionsBinder.BindSmtp(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Smtp:Host"] = "h", ["Smtp:Port"] = "70000" }, "Smtp", range);
  Assert.Equal(new List<string> { "Port must be between 1 and 65535." }, range);
solution: |
  using System.Globalization;

  public class SmtpOptions
  {
      public string Host { get; set; } = "";
      public int Port { get; set; } = 25;
      public bool UseSsl { get; set; }
      public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
  }

  public static class OptionsBinder
  {
      public static SmtpOptions BindSmtp(Dictionary<string, string> config, string section, List<string> errors)
      {
          var o = new SmtpOptions();
          string Key(string name) => section + ":" + name;
          void Fail(string value, string type, string name) =>
              errors.Add($"Failed to convert '{value}' to {type} for {Key(name)}.");

          if (config.TryGetValue(Key("Host"), out var host))
              o.Host = host;

          if (config.TryGetValue(Key("Port"), out var port))
          {
              if (int.TryParse(port, NumberStyles.Integer, CultureInfo.InvariantCulture, out var p)) o.Port = p;
              else Fail(port, "Int32", "Port");
          }

          if (config.TryGetValue(Key("UseSsl"), out var ssl))
          {
              if (bool.TryParse(ssl, out var s)) o.UseSsl = s;
              else Fail(ssl, "Boolean", "UseSsl");
          }

          if (config.TryGetValue(Key("Timeout"), out var timeout))
          {
              if (TimeSpan.TryParse(timeout, CultureInfo.InvariantCulture, out var t)) o.Timeout = t;
              else Fail(timeout, "TimeSpan", "Timeout");
          }

          if (string.IsNullOrWhiteSpace(o.Host))
              errors.Add("Host is required.");
          if (o.Port is < 1 or > 65535)
              errors.Add("Port must be between 1 and 65535.");
          return o;
      }
  }
explain: |
  Привязка настроек — то же, что привязка модели: строки из конфигурации преобразуются в типы свойств, отсутствующие ключи оставляют значения по умолчанию. Проверку после привязки делает `Validate`/`ValidateDataAnnotations`, а `ValidateOnStart` запускает её при старте приложения.
variants:
  - prompt: |
      Допишите `OptionsMonitor<T>` — модель `IOptionsMonitor`. `CurrentValue` — текущее значение (сначала то, что передано в конструктор). `OnChange(listener)` подписывает обработчик и возвращает `IDisposable`; после его `Dispose` обработчик больше не вызывается (повторный `Dispose` ничего не делает). `Reload(value)` заменяет `CurrentValue` и вызывает всех подписанных обработчиков в порядке подписки с новым значением.
    starter: |
      public class OptionsMonitor<T>
      {
          public OptionsMonitor(T initial)
          {
          }

          public T CurrentValue { get; private set; }

          public IDisposable OnChange(Action<T> listener)
          {
          }

          public void Reload(T value)
          {
          }
      }
    tests: |
      var monitor = new OptionsMonitor<int>(25);
      Assert.Equal(25, monitor.CurrentValue);

      var seen = new List<string>();
      var a = monitor.OnChange(v => seen.Add("a" + v));
      var b = monitor.OnChange(v => seen.Add("b" + v));
      monitor.Reload(587);
      Assert.Equal(587, monitor.CurrentValue);
      Assert.Equal(new List<string> { "a587", "b587" }, seen);

      a.Dispose();
      a.Dispose();
      monitor.Reload(2525);
      Assert.Equal(new List<string> { "a587", "b587", "b2525" }, seen);

      b.Dispose();
      monitor.Reload(1);
      Assert.Equal(3, seen.Count);
      Assert.Equal(1, monitor.CurrentValue);
    solution: |
      public class OptionsMonitor<T>
      {
          private readonly List<Action<T>> _listeners = new();

          public OptionsMonitor(T initial)
          {
              CurrentValue = initial;
          }

          public T CurrentValue { get; private set; }

          public IDisposable OnChange(Action<T> listener)
          {
              _listeners.Add(listener);
              return new Subscription(() => _listeners.Remove(listener));
          }

          public void Reload(T value)
          {
              CurrentValue = value;
              foreach (var listener in _listeners.ToList())
                  listener(value);
          }

          private sealed class Subscription(Action unsubscribe) : IDisposable
          {
              private Action? _unsubscribe = unsubscribe;

              public void Dispose()
              {
                  _unsubscribe?.Invoke();
                  _unsubscribe = null;
              }
          }
      }
    explain: |
      Подписка возвращает `IDisposable`, чтобы её можно было отменить: иначе монитор-singleton держит ссылку на обработчик и на объект, которому он принадлежит, — утечка памяти. Обработчики перебираются по копии списка, чтобы отписка внутри обработчика не ломала перебор.
```

::::

::::traps

- **Конфигурация — строки по ключам с `:`**, ключи без учёта регистра.
- **Позже подключённый слой побеждает**: appsettings → appsettings.{Env} → user secrets → переменные окружения → командная строка.
- **В переменных окружения уровни — через `__`.**
- **`IOptions` не видит изменений**; `IOptionsSnapshot` — scoped, в singleton не внедрять; в singleton — `IOptionsMonitor`.
- **Без `ValidateOnStart` неверные настройки всплывут посреди работы.**
- **Секреты не в репозитории**; утёкший секрет меняют, а не удаляют коммит.

::::

::::summary

```quiz
id: config-recall
type: recall
prompt: Как устроены конфигурация и Options в ASP.NET Core?
answer: |
  **Конфигурация** — плоские пары «ключ → строка», вложенность через `:` (`Smtp:Port`, массивы `Servers:0`), ключи без учёта регистра. `Configuration["…"]`, `GetValue<T>`, `GetConnectionString`, `GetSection`.
  **Слои** (позже — сильнее): `appsettings.json` → `appsettings.{Environment}.json` → user secrets (Development) → переменные окружения (`Smtp__Port`) → аргументы командной строки.
  **Options:** `Configure<T>(section)` / `AddOptions<T>().BindConfiguration(...)`. `IOptions<T>` — singleton, без обновлений; `IOptionsSnapshot<T>` — scoped, свежий на запрос; `IOptionsMonitor<T>` — singleton, `CurrentValue`, `OnChange`. Проверка: `ValidateDataAnnotations`, `Validate`, `ValidateOnStart`.
  **Секреты:** не в репозитории; user secrets при разработке, переменные окружения / Kubernetes Secrets / Key Vault на сервере. Утёк — заменить.
  **Middle:** именованные настройки (`Get(name)`), `PostConfigure`, отписка от `OnChange`.
```

::::

::::test

```quiz
id: test-flat-keys
type: choice
part: "Источники конфигурации"
prompt: "В appsettings.json: { \"Db\": { \"Replicas\": [\"r1\", \"r2\"] } }. Каким ключом прочитать \"r2\"?"
options:
  - "Db:Replicas:1"
  - "Db.Replicas[1]"
  - "Db:Replicas:2"
  - "Db__Replicas__r2"
answer: 0
explain: |
  Уровни соединяются двоеточием, элементы массива получают индексы с нуля.
```

```quiz
id: test-case
type: choice
part: "Источники конфигурации"
prompt: "Код читает Configuration[\"smtp:host\"], а в файле ключ записан как \"Smtp\": { \"Host\": … }. Что вернётся?"
options:
  - "Значение Host: ключи конфигурации не зависят от регистра"
  - "null: регистр не совпадает"
  - "Исключение KeyNotFoundException"
  - "Пустая строка"
answer: 0
explain: |
  Конфигурация сравнивает ключи без учёта регистра.
```

```quiz
id: test-cmdline
type: choice
part: "Источники конфигурации"
prompt: Ключ Port задан в appsettings.json, в переменной окружения и в аргументе командной строки --Port=9000. Какое значение победит по умолчанию?
options:
  - "Из командной строки"
  - "Из переменной окружения"
  - "Из appsettings.json"
  - "Будет ошибка конфликта"
answer: 0
explain: |
  Аргументы командной строки подключаются последними и перекрывают все остальные слои.
```

```quiz
id: test-missing-key
type: choice
part: "Источники конфигурации"
prompt: Чему равно Configuration.GetValue<int>("Cache:Size", 100), если ключа Cache:Size нигде нет?
options:
  - "100"
  - "0"
  - "Исключение"
  - "null"
answer: 0
explain: |
  Второй аргумент — значение по умолчанию на случай отсутствующего ключа.
```

```quiz
id: test-bind-default
type: choice
part: "Options"
prompt: "У класса настроек свойство public int Retries { get; set; } = 3; в секции конфигурации ключа Retries нет. Чему будет равно Retries после привязки?"
options:
  - "3"
  - "0"
  - "null"
  - "Привязка упадёт с ошибкой"
answer: 0
explain: |
  Привязка трогает только свойства, для которых нашёлся ключ. Остальные сохраняют значения, заданные в классе.
```

```quiz
id: test-ioptions-reload
type: choice
part: "Options"
prompt: Сервис получил IOptions<CacheOptions>, а затем на сервере поменяли appsettings.json. Что увидит сервис?
options:
  - "Старое значение до перезапуска приложения"
  - "Новое значение сразу"
  - "Исключение при следующем чтении"
  - "null"
answer: 0
explain: |
  `IOptions<T>` вычисляет значение один раз. Изменения видят `IOptionsSnapshot` (со следующего запроса) и `IOptionsMonitor`.
```

```quiz
id: test-snapshot-singleton
type: choice
part: "Options"
prompt: Почему IOptionsSnapshot<T> нельзя внедрить в singleton-сервис?
options:
  - "Он scoped: singleton захватил бы его навсегда, а в Development контейнер бросит исключение"
  - "Он доступен только в контроллерах"
  - "Он не умеет читать appsettings.json"
  - "Можно, это рекомендуемый способ"
answer: 0
explain: |
  Это захваченная зависимость. Singleton, которому нужны свежие настройки, использует `IOptionsMonitor`.
```

```quiz
id: test-lazy-validation
type: choice
part: "Options"
prompt: Настройки зарегистрированы с ValidateDataAnnotations(), но без ValidateOnStart(). Обязательный Host не задан. Когда проявится ошибка?
options:
  - "При первом обращении к options.Value — исключением OptionsValidationException"
  - "При запуске приложения"
  - "При сборке проекта"
  - "Никогда, ValidateDataAnnotations без ValidateOnStart не работает"
answer: 0
explain: |
  Проверка ленивая: она выполняется, когда значение настроек впервые вычисляется.
```

```quiz
id: test-user-secrets
type: choice
part: "Секреты"
prompt: Где хранятся значения, заданные командой dotnet user-secrets set?
options:
  - "В файле в профиле пользователя, вне папки проекта"
  - "В appsettings.Development.json"
  - "В зашифрованном виде прямо в .csproj"
  - "На серверах Microsoft"
answer: 0
explain: |
  Поэтому они не попадают в репозиторий. Это средство для разработки: в production секреты приходят из переменных окружения или хранилища секретов.
```

```quiz
id: test-user-secrets-prod
type: choice
part: "Секреты"
prompt: Подключаются ли user secrets в окружении Production по умолчанию?
options:
  - "Нет, только в Development"
  - "Да, всегда"
  - "Да, если файл существует"
  - "Только при запуске из Visual Studio"
answer: 0
explain: |
  `CreateBuilder` подключает user secrets только в окружении Development.
```

```quiz
id: test-vault
type: choice
part: "Секреты"
prompt: Ключ подписи перенесли из переменной окружения в Azure Key Vault. Что нужно поменять в коде, который читает Configuration["Jwt:Key"]?
options:
  - "Ничего: Key Vault подключается как ещё один поставщик конфигурации"
  - "Переписать все места чтения на клиент Key Vault"
  - "Поменять ключ на KeyVault:Jwt:Key"
  - "Перейти с IConfiguration на файлы"
answer: 0
explain: |
  Код работает с конфигурацией, а источник значения определяется набором поставщиков.
```

```quiz
id: test-named
type: choice
part: "Секреты"
level: middle
prompt: Зачем освобождать IDisposable, который вернул IOptionsMonitor.OnChange?
options:
  - "Иначе монитор-singleton продолжит вызывать обработчик и держать в памяти объект, которому тот принадлежит"
  - "Иначе настройки перестанут обновляться"
  - "Это требование компилятора"
  - "Иначе приложение не остановится"
answer: 0
explain: |
  Монитор живёт всё время работы приложения. Неотменённая подписка — классическая утечка через событие.
```

```quiz
id: test-postconfigure
type: choice
part: "Секреты"
level: middle
prompt: Когда выполняется PostConfigure<T>?
options:
  - "После всех Configure<T> для этого типа — когда нужно вычислить значение из уже заданных"
  - "До чтения appsettings.json"
  - "Только при изменении файла"
  - "При остановке приложения"
answer: 0
explain: |
  Сначала применяются все `Configure`, затем все `PostConfigure` — так можно дописать значения по умолчанию или производные поля.
```

::::
