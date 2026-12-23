---
id: arch.distributed.microservices
title: Микросервисы и взаимодействие
level: junior
tracks: [backend, fullstack]
minutes: 45
order: 4
requires: [arch.distributed.reliability]
quickCheck: [monolith-first, database-per-service, grpc-when, gateway-role]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-split
type: choice
prompt: Команда из трёх человек начинает новый продукт и хочет сразу сделать 12 микросервисов «чтобы было масштабируемо». Что вероятнее всего?
options:
  - "Много времени уйдёт на инфраструктуру и связи между сервисами, а границы, выбранные наугад, придётся переделывать"
  - "Продукт выйдет быстрее"
  - "Система станет проще"
  - "Ошибок станет меньше"
answer: 0
explain: |
  Микросервисы решают проблемы больших команд и больших систем. В начале, когда предметная область ещё не понятна, они чаще добавляют сложности, чем убирают.
```

::::

::::part Монолит и микросервисы

### Что такое микросервисы

**Микросервисная архитектура** — система из небольших сервисов, каждый из которых:

- отвечает за одну бизнес-возможность (заказы, каталог, оплата);
- **развёртывается независимо** — новая версия каталога выходит без выпуска заказов;
- **владеет своими данными** — у каждого своя база, другие не лезут в неё напрямую;
- общается с другими по сети: HTTP, gRPC, сообщения.

**Монолит** — одно приложение, одна развёртка, обычно одна база.

### Что дают и чего стоят

| | Монолит | Микросервисы |
|---|---|---|
| Разработка в начале | быстро | медленно: инфраструктура, контракты |
| Развёртывание | всё целиком | по отдельности |
| Масштабирование | всё целиком | только нагруженные сервисы |
| Команды | мешают друг другу в одном коде | работают независимо |
| Технологии | одна | можно разные |
| Вызов другой части | вызов метода | сетевой вызов: задержка, сбои |
| Транзакции | обычные ACID | саги, согласованность в конечном счёте |
| Отладка и наблюдение | один процесс, один лог | трейсинг через десятки сервисов |

Главная выгода микросервисов — **организационная**: много команд выпускают свои части независимо. Технические плюсы (масштабирование частей) вторичны и часто достижимы в монолите.

### Сначала монолит

Распространённый совет — начинать с **модульного монолита**: одно приложение, внутри — модули с чёткими границами, без общих таблиц. Когда границы проверены временем, а модуль действительно нужно выпускать или масштабировать отдельно, его выделяют в сервис.

**Распределённый монолит** — худший вариант: сервисы разделены по сети, но изменить один нельзя без одновременного изменения других, они делят базу и вызывают друг друга по цепочке синхронно. Сложность микросервисов без их выгод.

### Границы сервисов

Сервис выделяют по **бизнес-возможности**, а не по технической роли. «Сервис заказов» — хорошо; «сервис базы данных» или «сервис валидации» — плохо: любое изменение затронет несколько сервисов сразу.

В DDD границы называют **ограниченными контекстами** (bounded context): внутри контекста слова имеют одно значение. «Товар» в каталоге — описание и фото, на складе — место и количество, в доставке — вес и габариты. Это разные модели, и это нормально.

```quiz
id: monolith-first
type: choice
prompt: Когда переход на микросервисы оправдан больше всего?
options:
  - "Когда много команд мешают друг другу в одном коде и им нужно выпускать свои части независимо"
  - "В самом начале нового продукта небольшой командой"
  - "Когда хочется попробовать новые технологии"
  - "Всегда, монолит устарел"
answer: 0
explain: |
  Главная выгода — независимые команды и развёртывание. Для маленькой команды на старте разумнее модульный монолит.
variants:
  - prompt: Что такое распределённый монолит?
    options:
      - "Сервисы разделены по сети, но тесно связаны: общая база, синхронные цепочки, изменения только одновременно"
      - "Монолит, развёрнутый на нескольких серверах"
      - "Модульный монолит"
      - "Правильно построенные микросервисы"
    explain: |
      Это сложность распределённой системы без выгоды независимости.
```

```quiz
id: database-per-service
type: choice
prompt: Сервис оплаты читает таблицу orders напрямую из базы сервиса заказов. Чем это плохо?
options:
  - "Сервисы связаны через схему: изменение таблицы в заказах ломает оплату, и выпускать их независимо уже нельзя"
  - "Ничем, так быстрее"
  - "PostgreSQL этого не позволяет"
  - "Нарушается только стиль кода"
answer: 0
explain: |
  Каждый сервис владеет своими данными и отдаёт их через API или события.
variants:
  - prompt: Как сервису оплаты получить сумму заказа, если у каждого сервиса своя база?
    options:
      - "Запросить у сервиса заказов через API или хранить копию из события OrderPlaced"
      - "Подключиться к базе заказов"
      - "Попросить администратора копировать таблицы"
      - "Никак"
    explain: |
      Копия данных из событий избавляет от синхронного вызова, но она согласована в конечном счёте.
```

::::

::::part HTTP, gRPC и сообщения

### Синхронно: REST поверх HTTP

Самый простой и понятный способ: JSON по HTTP. В .NET — типизированный клиент через `IHttpClientFactory`:

```csharp
builder.Services.AddHttpClient<CatalogClient>(c => c.BaseAddress = new Uri("http://catalog"))
    .AddStandardResilienceHandler();

public class CatalogClient(HttpClient http)
{
    public Task<ProductDto?> GetAsync(int id, CancellationToken ct) =>
        http.GetFromJsonAsync<ProductDto>($"/products/{id}", ct);
}
```

`HttpClient` не создают через `new` на каждый запрос (исчерпание сокетов) и не держат один статический навсегда (не видит смену DNS). Фабрика решает обе проблемы, переиспользуя обработчики с ограниченным сроком жизни.

### Синхронно: gRPC

**gRPC** — фреймворк удалённых вызовов от Google. Контракт описывается в `.proto`-файле, из него генерируются клиент и сервер:

```text
service Catalog {
  rpc GetProduct (ProductRequest) returns (ProductReply);
}

message ProductRequest { int32 id = 1; }
message ProductReply { int32 id = 1; string name = 2; double price = 3; }
```

Особенности:

- **Protocol Buffers** — компактный двоичный формат, быстрее и меньше JSON;
- работает поверх **HTTP/2**, поддерживает **потоковую передачу** в обе стороны;
- **строгий контракт**: клиент и сервер генерируются из одного файла, ошибки типов видны при сборке;
- номера полей (`= 1`, `= 2`) — часть контракта: поля можно добавлять, а номера существующих менять нельзя.

Минусы: двоичный формат не прочитать глазами, браузеры напрямую gRPC не поддерживают (нужен gRPC-Web или шлюз). Поэтому типичная схема: **REST — наружу** (браузеры, партнёры), **gRPC — между внутренними сервисами**, где важна скорость.

### Асинхронно: сообщения

Если вызывающему не нужен ответ прямо сейчас, лучше событие через брокер: сервисы не зависят от доступности друг друга. Правило: **команды и запросы данных** («дай цену») — синхронно; **оповещения о фактах** («заказ оформлен») — асинхронно.

### Цепочки синхронных вызовов

A вызывает B, B вызывает C, C вызывает D. Доступность цепочки — произведение доступностей: четыре сервиса по 99,9 % дают около 99,6 %. Задержки складываются. Длинные синхронные цепочки — признак неудачных границ: возможно, данные стоит дублировать через события или объединить сервисы.

```quiz
id: grpc-when
type: choice
prompt: Где gRPC подходит лучше REST?
options:
  - "Для частых вызовов между внутренними сервисами, где важны скорость и строгий контракт"
  - "Для публичного API, который вызывает браузер напрямую"
  - "Для API, который партнёры читают в браузере"
  - "Нигде"
answer: 0
explain: |
  Двоичный формат и HTTP/2 дают скорость, а генерация из `.proto` — строгий контракт. Браузерам нужен REST или gRPC-Web.
variants:
  - prompt: Какое изменение .proto-контракта ломает существующих клиентов?
    options:
      - "Изменить номер существующего поля"
      - "Добавить новое поле с новым номером"
      - "Добавить новый метод в сервис"
      - "Добавить комментарий"
    explain: |
      В двоичном формате поля определяются по номерам, а не по именам.
```

```quiz
id: sync-or-async
type: choice
prompt: Сервису корзины нужна актуальная цена товара, чтобы показать её пользователю. Как получить её?
options:
  - "Синхронным запросом к каталогу (или из локальной копии, обновляемой событиями)"
  - "Опубликовать событие и ждать ответное событие"
  - "Прочитать базу каталога напрямую"
  - "Захардкодить цены"
answer: 0
explain: |
  Пользователь ждёт ответ сейчас. Синхронный вызов проще; локальная копия из событий быстрее и не зависит от каталога, но может немного отставать.
```

```quiz
id: httpclient-factory
type: choice
prompt: Почему HttpClient не создают через new на каждый запрос?
options:
  - "Каждый экземпляр открывает свои соединения, и под нагрузкой можно исчерпать сокеты"
  - "Это запрещено компилятором"
  - "HttpClient нельзя создать через new"
  - "Он не умеет отправлять JSON"
answer: 0
explain: |
  `IHttpClientFactory` переиспользует обработчики соединений и периодически их обновляет, чтобы видеть смену DNS.
```

::::

::::part Инфраструктура микросервисов

### API Gateway

Клиенту (мобильному приложению) не нужно знать адреса двадцати сервисов. **API-шлюз** — единая точка входа:

- **маршрутизация** запросов к нужным сервисам (`/orders/*` → сервис заказов);
- **сквозные задачи**: аутентификация, ограничение частоты, TLS, логирование;
- **агрегация**: один запрос клиента собирает данные из нескольких сервисов.

В .NET шлюз часто строят на **YARP** (Yet Another Reverse Proxy) от Microsoft или используют готовые: Nginx, Kong, облачные шлюзы. Вариант **BFF** (Backend for Frontend) — отдельный шлюз под каждый тип клиента (веб, мобильное), со своими агрегатами.

### Обнаружение сервисов

Экземпляры сервисов появляются и исчезают (масштабирование, перезапуски), их адреса меняются. **Обнаружение сервисов** (service discovery) позволяет обращаться по имени (`http://catalog`), а не по IP. В Kubernetes это делает встроенный DNS и объект Service: имя указывает на балансировщик перед всеми живыми экземплярами.

### Контейнеры и оркестрация

Каждый сервис упаковывают в **контейнер** (Docker): приложение со всеми зависимостями в одном образе. **Оркестратор** (Kubernetes) запускает нужное число экземпляров, перезапускает упавшие (по health checks), распределяет трафик, обновляет версии без простоя. Для локальной разработки — `docker compose` или .NET Aspire.

### Конфигурация и секреты

Строки подключения и ключи не хранят в коде: переменные окружения, секреты Kubernetes, Azure Key Vault, HashiCorp Vault. В ASP.NET Core всё это подключается как источники конфигурации.

:::level middle

### Версионирование API

Сервисы выпускаются независимо, значит, старые клиенты и новые серверы работают одновременно. Правила: изменения **обратно совместимы** (добавлять поля и эндпоинты, не удалять и не менять смысл), несовместимые изменения — новая версия (`/v2/orders` или заголовок), старая поддерживается, пока ею пользуются. **Контрактные тесты** (Pact) проверяют, что поставщик не сломал ожидания потребителей.

### Strangler fig

Переписывать монолит целиком рискованно. Паттерн **«душащий фикус»**: шлюз перед монолитом, новые или выделенные функции реализуются в сервисах, и шлюз постепенно переключает на них маршруты. Монолит «усыхает», пока от него ничего не останется (или останется ядро, которое и так работает хорошо).

```quiz
id: strangler
type: choice
prompt: Как постепенно перевести большой монолит на сервисы без переписывания с нуля?
options:
  - "Strangler fig: поставить шлюз и по одной переключать функции на новые сервисы"
  - "Остановить разработку на год и переписать всё"
  - "Скопировать монолит в 10 контейнеров"
  - "Разделить базу данных на 10 частей за выходные"
answer: 0
explain: |
  Каждый шаг небольшой и обратимый, система всё время работает.
```

:::

```quiz
id: gateway-role
type: choice
prompt: Что из этого — типичная задача API-шлюза?
options:
  - "Единая точка входа: маршрутизация к сервисам, аутентификация, ограничение частоты"
  - "Хранение данных всех сервисов"
  - "Выполнение бизнес-логики заказов"
  - "Компиляция сервисов"
answer: 0
explain: |
  Бизнес-логика в шлюзе превращает его в новый монолит.
variants:
  - prompt: Что такое BFF (Backend for Frontend)?
    options:
      - "Отдельный шлюз под конкретный тип клиента, который собирает данные именно в нужном ему виде"
      - "База данных для фронтенда"
      - "Библиотека для React"
      - "Сервис аутентификации"
    explain: |
      Мобильному приложению нужен компактный ответ, веб-кабинету — подробный.
```

```quiz
id: discovery
type: choice
prompt: Как в Kubernetes сервис заказов находит экземпляры каталога, если их IP постоянно меняются?
options:
  - "Обращается по имени Service (например, http://catalog), а встроенный DNS направляет на живые экземпляры"
  - "Хранит список IP в appsettings.json"
  - "Сканирует сеть"
  - "Спрашивает администратора"
answer: 0
explain: |
  Это обнаружение сервисов: адрес по имени вместо конкретного IP.
```

::::

::::practice

```quiz
id: gateway-task
type: code
lang: csharp
prompt: |
  Допишите `Gateway` — маршрутизацию API-шлюза. `Map(prefix, service)` регистрирует префикс пути (например, `/api/orders`). `Resolve(path)` возвращает `(Service, Path)`: сервис с **самым длинным** подходящим префиксом и путь без префикса (пустой остаток — `"/"`). Префикс подходит, если путь равен ему или продолжается после него символом `/` (`/api/orders` подходит к `/api/orders/5`, но не к `/api/ordersX`). Сравнение без учёта регистра. Нет подходящего префикса — `null`. Строка запроса (`?…`) сохраняется в остатке.
starter: |
  public class Gateway
  {
      public void Map(string prefix, string service)
      {
      }

      public (string Service, string Path)? Resolve(string path)
      {
      }
  }
tests: |
  var gw = new Gateway();
  gw.Map("/api", "legacy");
  gw.Map("/api/orders", "orders");
  gw.Map("/api/orders/reports", "reports");
  gw.Map("/api/catalog", "catalog");

  Assert.Equal(("orders", "/5"), gw.Resolve("/api/orders/5"));
  Assert.Equal(("orders", "/"), gw.Resolve("/API/Orders"));
  Assert.Equal(("reports", "/2026?format=csv"), gw.Resolve("/api/orders/reports/2026?format=csv"));
  Assert.Equal(("legacy", "/ordersX"), gw.Resolve("/api/ordersX"));
  Assert.Equal(("catalog", "/?q=tea"), gw.Resolve("/api/catalog?q=tea"));
  Assert.Null(gw.Resolve("/health"));
solution: |
  public class Gateway
  {
      private readonly List<(string Prefix, string Service)> _routes = new();

      public void Map(string prefix, string service) => _routes.Add((prefix.TrimEnd('/'), service));

      public (string Service, string Path)? Resolve(string path)
      {
          var query = "";
          var q = path.IndexOf('?');
          if (q >= 0)
          {
              query = path[q..];
              path = path[..q];
          }

          foreach (var (prefix, service) in _routes.OrderByDescending(r => r.Prefix.Length))
          {
              if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
              var rest = path[prefix.Length..];
              if (rest.Length > 0 && rest[0] != '/') continue;
              return (service, (rest.Length == 0 ? "/" : rest) + query);
          }
          return null;
      }
  }
explain: |
  Самый длинный префикс побеждает, поэтому `/api/orders/reports` уходит в отчёты, а не в заказы. Проверка символа после префикса не даёт `/api/ordersX` попасть в заказы. Так работают маршруты в YARP, Nginx и других обратных прокси.
variants:
  - prompt: |
      Допишите `ServiceRegistry` — обнаружение сервисов с балансировкой по кругу. `Register(service, address)` добавляет экземпляр (повтор того же адреса игнорируется). `Deregister(service, address)` удаляет. `MarkDown(service, address)` и `MarkUp(service, address)` меняют здоровье экземпляра (новый экземпляр здоров). `Next(service)` возвращает адрес следующего здорового экземпляра по кругу в порядке регистрации; нет здоровых — `InvalidOperationException($"No healthy instances of {service}")`. Круг продолжается с места, где остановился, даже если состав менялся (берётся следующий по порядку здоровый после последнего выданного).
    starter: |
      public class ServiceRegistry
      {
          public void Register(string service, string address)
          {
          }

          public void Deregister(string service, string address)
          {
          }

          public void MarkDown(string service, string address)
          {
          }

          public void MarkUp(string service, string address)
          {
          }

          public string Next(string service)
          {
          }
      }
    tests: |
      var reg = new ServiceRegistry();
      reg.Register("catalog", "10.0.0.1");
      reg.Register("catalog", "10.0.0.2");
      reg.Register("catalog", "10.0.0.3");
      reg.Register("catalog", "10.0.0.1");

      Assert.Equal("10.0.0.1", reg.Next("catalog"));
      Assert.Equal("10.0.0.2", reg.Next("catalog"));
      reg.MarkDown("catalog", "10.0.0.3");
      Assert.Equal("10.0.0.1", reg.Next("catalog"));
      Assert.Equal("10.0.0.2", reg.Next("catalog"));
      reg.MarkUp("catalog", "10.0.0.3");
      Assert.Equal("10.0.0.3", reg.Next("catalog"));
      reg.Deregister("catalog", "10.0.0.1");
      Assert.Equal("10.0.0.2", reg.Next("catalog"));

      reg.MarkDown("catalog", "10.0.0.2");
      reg.MarkDown("catalog", "10.0.0.3");
      var e = Assert.Throws<InvalidOperationException>(() => reg.Next("catalog"));
      Assert.Equal("No healthy instances of catalog", e.Message);
      Assert.Throws<InvalidOperationException>(() => reg.Next("orders"));
    solution: |
      public class ServiceRegistry
      {
          private readonly Dictionary<string, List<(string Address, bool Healthy)>> _instances = new();
          private readonly Dictionary<string, string> _last = new();

          private List<(string Address, bool Healthy)> List(string service)
          {
              if (!_instances.TryGetValue(service, out var list))
                  _instances[service] = list = new();
              return list;
          }

          public void Register(string service, string address)
          {
              var list = List(service);
              if (!list.Any(i => i.Address == address)) list.Add((address, true));
          }

          public void Deregister(string service, string address) =>
              List(service).RemoveAll(i => i.Address == address);

          private void SetHealth(string service, string address, bool healthy)
          {
              var list = List(service);
              var index = list.FindIndex(i => i.Address == address);
              if (index >= 0) list[index] = (address, healthy);
          }

          public void MarkDown(string service, string address) => SetHealth(service, address, false);

          public void MarkUp(string service, string address) => SetHealth(service, address, true);

          public string Next(string service)
          {
              var list = List(service);
              var healthy = list.Where(i => i.Healthy).Select(i => i.Address).ToList();
              if (healthy.Count == 0) throw new InvalidOperationException($"No healthy instances of {service}");

              var start = 0;
              if (_last.TryGetValue(service, out var last))
                  start = list.FindIndex(i => i.Address == last) + 1;

              for (int k = 0; k < list.Count; k++)
              {
                  var candidate = list[(start + k) % list.Count];
                  if (candidate.Healthy)
                  {
                      _last[service] = candidate.Address;
                      return candidate.Address;
                  }
              }
              throw new InvalidOperationException($"No healthy instances of {service}");
          }
      }
    explain: |
      Нездоровые экземпляры пропускаются, но остаются в реестре — когда поднимутся, снова получат трафик. Так работают балансировщики с health checks. В Kubernetes вам этот код писать не нужно, но понимать, почему запросы не идут на упавший под, полезно.
```

```quiz
id: aggregate-task
type: code
lang: csharp
prompt: |
  Допишите `OrderPageAggregator` — агрегацию в шлюзе (BFF). `GetAsync(orderId)` параллельно запрашивает заказ (`IOrders.GetAsync`), а затем, зная `ProductIds`, — товары (`ICatalog.GetAsync` для каждого id, тоже параллельно) и рекомендации (`IRecommendations.GetAsync(orderId)`). Каталог и заказ критичны: их ошибка пробрасывается. Рекомендации — нет: если они бросили исключение, вернуть пустой список и `Degraded = true`. Результат: `OrderPage(int OrderId, List<string> Products, List<string> Recommendations, bool Degraded)`; товары — в порядке `ProductIds`.
starter: |
  public record OrderDto(int Id, List<int> ProductIds);
  public record OrderPage(int OrderId, List<string> Products, List<string> Recommendations, bool Degraded);

  public interface IOrders { Task<OrderDto> GetAsync(int id); }
  public interface ICatalog { Task<string> GetAsync(int productId); }
  public interface IRecommendations { Task<List<string>> GetAsync(int orderId); }

  public class FakeOrders : IOrders
  {
      public Task<OrderDto> GetAsync(int id) =>
          id == 404 ? throw new KeyNotFoundException() : Task.FromResult(new OrderDto(id, new List<int> { 3, 1, 2 }));
  }

  public class FakeCatalog : ICatalog
  {
      public int Calls;
      public async Task<string> GetAsync(int productId)
      {
          Calls++;
          await Task.Yield();
          return "product-" + productId;
      }
  }

  public class FakeRecommendations(bool fail) : IRecommendations
  {
      public Task<List<string>> GetAsync(int orderId) =>
          fail ? Task.FromException<List<string>>(new TimeoutException()) : Task.FromResult(new List<string> { "tea" });
  }

  public class OrderPageAggregator(IOrders orders, ICatalog catalog, IRecommendations recommendations)
  {
      public async Task<OrderPage> GetAsync(int orderId)
      {
      }
  }
tests: |
  var catalog = new FakeCatalog();
  var ok = await new OrderPageAggregator(new FakeOrders(), catalog, new FakeRecommendations(false)).GetAsync(7);
  Assert.Equal(7, ok.OrderId);
  Assert.Equal(new List<string> { "product-3", "product-1", "product-2" }, ok.Products);
  Assert.Equal(new List<string> { "tea" }, ok.Recommendations);
  Assert.False(ok.Degraded);
  Assert.Equal(3, catalog.Calls);

  var degraded = await new OrderPageAggregator(new FakeOrders(), new FakeCatalog(), new FakeRecommendations(true)).GetAsync(7);
  Assert.True(degraded.Degraded);
  Assert.Equal(0, degraded.Recommendations.Count);
  Assert.Equal(3, degraded.Products.Count);

  await Assert.ThrowsAsync<KeyNotFoundException>(() => new OrderPageAggregator(new FakeOrders(), new FakeCatalog(), new FakeRecommendations(false)).GetAsync(404));
solution: |
  public record OrderDto(int Id, List<int> ProductIds);
  public record OrderPage(int OrderId, List<string> Products, List<string> Recommendations, bool Degraded);

  public interface IOrders { Task<OrderDto> GetAsync(int id); }
  public interface ICatalog { Task<string> GetAsync(int productId); }
  public interface IRecommendations { Task<List<string>> GetAsync(int orderId); }

  public class FakeOrders : IOrders
  {
      public Task<OrderDto> GetAsync(int id) =>
          id == 404 ? throw new KeyNotFoundException() : Task.FromResult(new OrderDto(id, new List<int> { 3, 1, 2 }));
  }

  public class FakeCatalog : ICatalog
  {
      public int Calls;
      public async Task<string> GetAsync(int productId)
      {
          Calls++;
          await Task.Yield();
          return "product-" + productId;
      }
  }

  public class FakeRecommendations(bool fail) : IRecommendations
  {
      public Task<List<string>> GetAsync(int orderId) =>
          fail ? Task.FromException<List<string>>(new TimeoutException()) : Task.FromResult(new List<string> { "tea" });
  }

  public class OrderPageAggregator(IOrders orders, ICatalog catalog, IRecommendations recommendations)
  {
      public async Task<OrderPage> GetAsync(int orderId)
      {
          var recommendationsTask = SafeRecommendations(orderId);
          var order = await orders.GetAsync(orderId);
          var products = await Task.WhenAll(order.ProductIds.Select(catalog.GetAsync));
          var (recs, degraded) = await recommendationsTask;
          return new OrderPage(order.Id, products.ToList(), recs, degraded);
      }

      private async Task<(List<string>, bool)> SafeRecommendations(int orderId)
      {
          try
          {
              return (await recommendations.GetAsync(orderId), false);
          }
          catch (Exception)
          {
              return (new List<string>(), true);
          }
      }
  }
explain: |
  Рекомендации запускаются сразу и идут параллельно с заказом и каталогом, а товары запрашиваются одновременно через `Task.WhenAll` — суммарное время равно самому долгому вызову, а не сумме. Некритичная зависимость обёрнута в `try/catch`: её сбой ухудшает страницу, но не ломает её.
variants:
  - prompt: |
      Допишите `ChainAvailability` — расчёт доступности цепочки синхронных вызовов. `Serial(params double[] availabilities)` — доступность цепочки, где нужны все сервисы (произведение). `Parallel(params double[] availabilities)` — доступность группы резервных экземпляров, где достаточно одного (1 минус произведение вероятностей отказа). `Nines(availability)` — число «девяток»: сколько первых цифр после «0.» равны 9 при записи с точностью до 6 знаков (`0.999` → 3, `0.9995` → 3, `0.99` → 2, `0.5` → 0). Значения вне [0, 1] — `ArgumentOutOfRangeException`. Результаты `Serial` и `Parallel` округляются до 6 знаков.
    starter: |
      public static class ChainAvailability
      {
          public static double Serial(params double[] availabilities)
          {
          }

          public static double Parallel(params double[] availabilities)
          {
          }

          public static int Nines(double availability)
          {
          }
      }
    tests: |
      Assert.Equal(0.996006, ChainAvailability.Serial(0.999, 0.999, 0.999, 0.999));
      Assert.Equal(0.9999, ChainAvailability.Parallel(0.99, 0.99));
      Assert.Equal(0.998001, ChainAvailability.Serial(0.999, 0.999));
      Assert.Equal(3, ChainAvailability.Nines(0.999));
      Assert.Equal(3, ChainAvailability.Nines(0.9995));
      Assert.Equal(2, ChainAvailability.Nines(0.996006));
      Assert.Equal(4, ChainAvailability.Nines(ChainAvailability.Parallel(0.99, 0.99)));
      Assert.Equal(0, ChainAvailability.Nines(0.5));
      Assert.Throws<ArgumentOutOfRangeException>(() => ChainAvailability.Serial(0.9, 1.1));
    solution: |
      public static class ChainAvailability
      {
          private static void Check(double[] values)
          {
              if (values.Any(v => v < 0 || v > 1)) throw new ArgumentOutOfRangeException(nameof(values));
          }

          public static double Serial(params double[] availabilities)
          {
              Check(availabilities);
              return Math.Round(availabilities.Aggregate(1.0, (acc, a) => acc * a), 6);
          }

          public static double Parallel(params double[] availabilities)
          {
              Check(availabilities);
              var allFail = availabilities.Aggregate(1.0, (acc, a) => acc * (1 - a));
              return Math.Round(1 - allFail, 6);
          }

          public static int Nines(double availability)
          {
              var digits = availability.ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture)[2..];
              return digits.TakeWhile(c => c == '9').Count();
          }
      }
    explain: |
      Четыре сервиса по «три девятки» (около 9 часов простоя в год у каждого) в синхронной цепочке дают уже две девятки — около 35 часов простоя в год. Резервирование работает наоборот: два экземпляра по 99 % дают 99,99 %. Поэтому длинные синхронные цепочки опасны, а несколько экземпляров каждого сервиса — норма.
```

::::

::::traps

- **Микросервисы решают организационные проблемы**, а не делают систему проще.
- **Начинать с модульного монолита**, выделять сервисы по проверенным границам.
- **Общая база у сервисов — распределённый монолит.**
- **Границы — по бизнес-возможностям**, не по техническим ролям.
- **Длинные синхронные цепочки** складывают задержки и перемножают доступность.
- **`HttpClient` — через `IHttpClientFactory`.**
- **Номера полей в `.proto` не меняют.**
- **Бизнес-логика в шлюзе — новый монолит.**

::::

::::summary

```quiz
id: microservices-recall
type: recall
prompt: Что нужно знать о микросервисах и их взаимодействии?
answer: |
  **Определение:** независимое развёртывание, бизнес-возможность, своя база, общение по сети.
  **Плюсы/минусы:** независимые команды и выпуски, масштабирование частей vs сетевые вызовы, eventual consistency, саги, сложная отладка. Начинать с модульного монолита; распределённый монолит — худший вариант. Границы — bounded context.
  **Синхронно:** REST/JSON через `IHttpClientFactory` и типизированные клиенты; gRPC — Protobuf, HTTP/2, стриминг, контракт из `.proto` (номера полей неизменны); REST наружу, gRPC внутри.
  **Асинхронно:** события через брокер для оповещений; синхронно — когда ответ нужен сейчас.
  **Цепочки:** задержки складываются, доступность перемножается.
  **Инфраструктура:** API Gateway (маршрутизация, аутентификация, rate limit, агрегация; YARP), BFF, service discovery (DNS Kubernetes), контейнеры и оркестрация, секреты вне кода.
  **Middle:** обратная совместимость и версии API, контрактные тесты, strangler fig.
```

::::

::::test

```quiz
id: test-independent-deploy
type: choice
part: "Монолит и микросервисы"
prompt: Какое свойство считается ключевым для микросервиса?
options:
  - "Независимое развёртывание: его новую версию можно выпустить без выпуска других сервисов"
  - "Размер не больше 100 строк кода"
  - "Написан на другом языке, чем остальные"
  - "Работает без базы данных"
answer: 0
explain: |
  Если сервисы приходится выпускать вместе, это распределённый монолит.
```

```quiz
id: test-bounded-context
type: choice
part: "Монолит и микросервисы"
prompt: Что такое ограниченный контекст (bounded context) в DDD?
options:
  - "Граница, внутри которой понятия предметной области имеют одно значение и одну модель"
  - "Ограничение на размер базы данных"
  - "Область видимости переменной"
  - "Лимит запросов к API"
answer: 0
explain: |
  «Товар» в каталоге и на складе — разные модели в разных контекстах.
```

```quiz
id: test-bad-boundary
type: choice
part: "Монолит и микросервисы"
prompt: Какое разделение на сервисы неудачное?
options:
  - "Сервис валидации, сервис базы данных и сервис бизнес-логики"
  - "Сервисы заказов, каталога и оплаты"
  - "Сервисы доставки и уведомлений"
  - "Сервисы склада и аналитики"
answer: 0
explain: |
  Деление по техническим ролям заставляет менять несколько сервисов ради одной функции.
```

```quiz
id: test-scale-part
type: choice
part: "Монолит и микросервисы"
prompt: Какое техническое преимущество дают микросервисы?
options:
  - "Можно масштабировать только нагруженные части, например каталог в распродажу"
  - "Вызовы между частями становятся быстрее"
  - "Транзакции становятся проще"
  - "Отладка становится проще"
answer: 0
explain: |
  Вызовы, транзакции и отладка, наоборот, усложняются.
```

```quiz
id: test-grpc-format
type: choice
part: "HTTP, gRPC и сообщения"
prompt: Какой формат данных использует gRPC по умолчанию?
options:
  - "Protocol Buffers — двоичный формат"
  - "JSON"
  - "XML"
  - "CSV"
answer: 0
explain: |
  Он компактнее и быстрее JSON, но не читается глазами.
```

```quiz
id: test-grpc-browser
type: choice
part: "HTTP, gRPC и сообщения"
prompt: Почему публичный API для браузеров обычно делают на REST, а не на gRPC?
options:
  - "Браузеры не поддерживают gRPC напрямую, нужен gRPC-Web или шлюз"
  - "gRPC медленнее REST"
  - "gRPC не умеет передавать данные"
  - "REST строже типизирован"
answer: 0
explain: |
  Внутри системы gRPC удобен, а наружу проще отдавать REST.
```

```quiz
id: test-grpc-streaming
type: choice
part: "HTTP, gRPC и сообщения"
prompt: Какая возможность gRPC неудобна в классическом REST?
options:
  - "Двунаправленная потоковая передача поверх одного соединения HTTP/2"
  - "Передача чисел"
  - "Аутентификация"
  - "Коды ошибок"
answer: 0
explain: |
  Сервер и клиент могут слать друг другу потоки сообщений.
```

```quiz
id: test-chain-latency
type: choice
part: "HTTP, gRPC и сообщения"
prompt: Цепочка A → B → C → D синхронна, каждый сервис доступен 99,9 % времени. Какова доступность всей цепочки примерно?
options:
  - "99,6 %: доступности перемножаются"
  - "99,9 %"
  - "99,99 %"
  - "100 %"
answer: 0
explain: |
  0,999⁴ ≈ 0,996. Каждое звено добавляет риск отказа.
```

```quiz
id: test-yarp
type: choice
part: "Инфраструктура микросервисов"
prompt: Что такое YARP?
options:
  - "Библиотека обратного прокси от Microsoft для построения API-шлюзов на .NET"
  - "Брокер сообщений"
  - "ORM"
  - "Формат сериализации"
answer: 0
explain: |
  Yet Another Reverse Proxy — маршрутизация, балансировка, трансформации запросов.
```

```quiz
id: test-orchestrator
type: choice
part: "Инфраструктура микросервисов"
prompt: Что делает оркестратор контейнеров вроде Kubernetes?
options:
  - "Запускает нужное число экземпляров, перезапускает упавшие, распределяет трафик и обновляет версии без простоя"
  - "Пишет код сервисов"
  - "Заменяет базу данных"
  - "Компилирует C#"
answer: 0
explain: |
  Он опирается на health checks, чтобы понимать, какие экземпляры здоровы.
```

```quiz
id: test-secrets
type: choice
part: "Инфраструктура микросервисов"
prompt: Где хранить строку подключения к базе с паролем для сервиса в продакшене?
options:
  - "В хранилище секретов или переменных окружения, а не в коде и не в репозитории"
  - "В appsettings.json в репозитории"
  - "В комментарии в коде"
  - "В README"
answer: 0
explain: |
  Key Vault, секреты Kubernetes, Vault — и подключение как источника конфигурации.
```

```quiz
id: test-contract-tests
type: choice
part: "Инфраструктура микросервисов"
level: middle
prompt: Зачем нужны контрактные тесты между сервисами?
options:
  - "Проверить, что новая версия поставщика не ломает ожидания существующих потребителей"
  - "Проверить скорость базы данных"
  - "Заменить юнит-тесты"
  - "Проверить юридические договоры"
answer: 0
explain: |
  Потребитель описывает ожидаемые запросы и ответы, а сборка поставщика проверяет, что они выполняются.
```

```quiz
id: test-versioning
type: choice
part: "Инфраструктура микросервисов"
level: middle
prompt: Нужно переименовать поле в ответе API, которым пользуются другие сервисы. Как поступить?
options:
  - "Добавить новое поле, оставить старое на переходный период или выпустить новую версию API"
  - "Переименовать сразу"
  - "Удалить поле"
  - "Остановить все сервисы и выпустить их одновременно"
answer: 0
explain: |
  Сервисы выпускаются независимо, поэтому изменения должны быть обратно совместимыми.
```

::::
