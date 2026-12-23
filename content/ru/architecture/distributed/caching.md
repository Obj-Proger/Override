---
id: arch.distributed.caching
title: Кэширование и Redis
level: junior
tracks: [backend, fullstack]
minutes: 50
order: 1
requires: [arch.design.behavioral]
quickCheck: [cache-aside-steps, memory-vs-distributed, invalidation-order, stampede]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-slow-catalog
type: choice
prompt: Страница каталога делает тяжёлый запрос к базе, данные меняются раз в час, а страницу открывают 500 раз в секунду. Что напрашивается?
options:
  - "Сохранить результат запроса в кэше и отдавать его, пока данные не изменятся или не истечёт срок"
  - "Купить сервер базы данных в 10 раз мощнее"
  - "Запретить открывать страницу чаще раза в минуту"
  - "Ничего, база справится"
answer: 0
explain: |
  Одинаковый результат 500 раз в секунду считать незачем. Кэш хранит готовый ответ ближе к приложению и снимает нагрузку с базы.
```

::::

::::part Зачем и где кэшировать

### Что такое кэш

**Кэш** — быстрое хранилище копий данных, которые дорого получать заново: результат запроса к базе, ответ внешнего API, отрисованная страница. Кэш почти всегда хранит данные в памяти и отвечает за доли миллисекунды, тогда как запрос к базе — миллисекунды и больше.

Цена кэша — **устаревшие данные**. Пока копия лежит в кэше, исходные данные могут измениться. Поэтому вопрос «как долго хранить и когда сбрасывать» — главный вопрос кэширования.

### Что кэшировать

Хорошие кандидаты:

- данные, которые **часто читают и редко меняют**: справочники, каталог, настройки;
- **дорогие** вычисления и запросы: агрегаты, отчёты, ответы медленных внешних API;
- данные, где небольшая задержка обновления **допустима**.

Плохие кандидаты: остаток денег на счёте, данные, уникальные для каждого запроса, то, что меняется чаще, чем читается.

### Уровни кэша

| Где | Пример | Особенность |
|---|---|---|
| Браузер и CDN | заголовки `Cache-Control`, `ETag` | ответ не доходит до сервера |
| Память процесса | `IMemoryCache` | быстрее всего, но у каждого экземпляра приложения свой |
| Распределённый кэш | Redis через `IDistributedCache` | общий для всех экземпляров, но это сетевой вызов |
| База данных | буферный кэш PostgreSQL | работает сам, без участия приложения |

### IMemoryCache

Кэш в памяти процесса. Регистрируется `services.AddMemoryCache()`:

```csharp
public class ProductService(IMemoryCache cache, AppDbContext db)
{
    public Task<Product?> GetAsync(int id) =>
        cache.GetOrCreateAsync($"product:{id}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            return db.Products.FindAsync(id).AsTask();
        });
}
```

Два вида срока жизни:

- **абсолютный** (`AbsoluteExpiration...`) — запись удаляется через заданное время после создания, сколько бы её ни читали;
- **скользящий** (`SlidingExpiration`) — срок продлевается при каждом обращении. Популярная запись может жить вечно, поэтому скользящий срок обычно сочетают с абсолютным.

Объекты в `IMemoryCache` хранятся **по ссылке**: если изменить полученный объект, изменится и закэшированный. Можно задать лимит размера (`SizeLimit`) — тогда у каждой записи указывают `Size`, а при переполнении кэш вытесняет записи.

### Проблема нескольких экземпляров

Приложение запущено в трёх экземплярах за балансировщиком. У каждого свой `IMemoryCache`. Администратор поменял цену — экземпляр A сбросил свою запись, а B и C ещё 10 минут показывают старую цену. Решения: распределённый кэш (общий для всех), короткий срок жизни или оповещение всех экземпляров о сбросе.

```quiz
id: memory-vs-distributed
type: choice
prompt: Приложение работает в трёх экземплярах. Почему IMemoryCache может показывать пользователям разные данные?
options:
  - "У каждого экземпляра свой кэш в памяти: сброс записи в одном не затрагивает остальные"
  - "IMemoryCache не работает в нескольких экземплярах"
  - "IMemoryCache хранит данные в базе"
  - "Балансировщик портит данные"
answer: 0
explain: |
  Общий для всех экземпляров кэш — распределённый (Redis). Либо короткий срок жизни, чтобы расхождение было недолгим.
variants:
  - prompt: Чем скользящий срок жизни записи отличается от абсолютного?
    options:
      - "Скользящий продлевается при каждом обращении, абсолютный истекает в фиксированный момент"
      - "Это одно и то же"
      - "Абсолютный продлевается при обращении"
      - "Скользящий срок есть только у Redis"
    explain: |
      Популярная запись со скользящим сроком может жить бесконечно, поэтому его сочетают с абсолютным.
```

```quiz
id: what-to-cache
type: choice
prompt: Что из этого — плохой кандидат для кэширования?
options:
  - "Текущий баланс счёта, по которому принимают решение о списании"
  - "Список стран и городов"
  - "Каталог товаров, который обновляется раз в час"
  - "Ответ медленного внешнего API курсов валют, обновляемых раз в день"
answer: 0
explain: |
  Решение по устаревшему балансу приведёт к ошибке в деньгах. Кэш подходит для данных, которые редко меняются и где небольшая задержка допустима.
```

::::

::::part Redis

### Что такое Redis

**Redis** — сервер, который хранит данные в оперативной памяти и отвечает за доли миллисекунды. Это хранилище «ключ — значение», но значения бывают разных типов:

| Тип | Команды | Применение |
|---|---|---|
| строка | `SET`, `GET`, `INCR`, `EXPIRE` | кэш, счётчики, флаги |
| хеш | `HSET`, `HGET` | объект с полями (профиль, корзина) |
| список | `LPUSH`, `RPOP` | простая очередь |
| множество | `SADD`, `SISMEMBER` | уникальные значения, теги |
| отсортированное множество | `ZADD`, `ZRANGE` | рейтинги, таблицы лидеров |

У любого ключа можно задать **TTL** — время жизни, после которого Redis удалит его сам:

```text
SET product:42 "{...json...}" EX 600   # сохранить на 600 секунд
GET product:42
TTL product:42                         # сколько секунд осталось
DEL product:42
```

Redis однопоточно выполняет команды, поэтому каждая команда атомарна: `INCR` безопасно увеличивает счётчик при одновременных запросах.

### Не только кэш

- **Сессии и данные пользователя** общие для всех экземпляров приложения.
- **Ограничение частоты запросов** (rate limiting) — счётчик `INCR` с TTL.
- **Распределённая блокировка** — `SET lock:job value NX EX 30` (установить, только если ключа нет).
- **Pub/Sub** — простая рассылка сообщений, в том числе сигналы «сбросьте кэш» для всех экземпляров.

### Сохранность данных

Redis держит данные в памяти, но умеет сохранять их на диск: снимки (RDB) раз в N секунд и журнал команд (AOF). Тем не менее, для кэша Redis считают **необязательным** хранилищем: если он недоступен или потерял данные, приложение должно работать дальше, просто медленнее, читая из базы.

Когда память заканчивается, Redis вытесняет ключи по политике `maxmemory-policy`, например `allkeys-lru` — давно не использованные.

### Redis в .NET

Два уровня:

- **`IDistributedCache`** — простой интерфейс: `GetAsync`, `SetAsync`, `RemoveAsync`, значения — массивы байтов (или строки через `GetStringAsync`). Подключается `services.AddStackExchangeRedisCache(o => o.Configuration = "localhost:6379")`. В разработке и тестах можно подставить реализацию в памяти.
- **StackExchange.Redis** напрямую (`IConnectionMultiplexer`) — когда нужны типы данных и команды Redis: хеши, `INCR`, `NX`, Pub/Sub. Подключение одно на приложение — регистрируют как singleton.

С .NET 9 есть **`HybridCache`** — двухуровневый кэш: память процесса плюс распределённый кэш, с защитой от одновременной загрузки одной записи.

```csharp
var json = await cache.GetStringAsync($"product:{id}");
if (json is null)
{
    var product = await db.Products.FindAsync(id);
    json = JsonSerializer.Serialize(product);
    await cache.SetStringAsync($"product:{id}", json,
        new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) });
}
return JsonSerializer.Deserialize<Product>(json);
```

В распределённом кэше объект **сериализуется**: в кэше лежит копия, а не ссылка, и изменение полученного объекта на кэш не влияет.

```quiz
id: redis-incr
type: choice
prompt: Почему для счётчика просмотров в Redis используют команду INCR, а не GET, прибавление в приложении и SET?
options:
  - "INCR атомарна; при GET + SET два одновременных запроса прочитают одно значение, и один инкремент потеряется"
  - "GET и SET не существуют"
  - "INCR работает без сети"
  - "Так меньше памяти"
answer: 0
explain: |
  Это классическая гонка «прочитать — изменить — записать». Атомарная команда на сервере её исключает.
variants:
  - prompt: Что делает ключ с TTL в Redis?
    options:
      - "Redis сам удаляет ключ, когда истекает заданное время жизни"
      - "Ключ становится доступным только для чтения"
      - "Ключ сохраняется на диск"
      - "Ключ копируется на другие серверы"
    explain: |
      `SET key value EX 600` или `EXPIRE key 600` — ключ проживёт 600 секунд.
```

```quiz
id: redis-down
type: choice
prompt: Redis, который используется как кэш, стал недоступен. Как должно вести себя приложение?
options:
  - "Продолжать работать, читая данные из базы, пусть медленнее"
  - "Возвращать 500 на все запросы"
  - "Остановиться до восстановления Redis"
  - "Показывать пустые страницы"
answer: 0
explain: |
  Кэш — ускорение, а не источник истины. Ошибки кэша логируют и обходят.
```

::::

::::part Стратегии и проблемы

### Cache-aside

Самая распространённая схема — **cache-aside** (ленивое кэширование), её код уже был выше:

1. Прочитать из кэша.
2. Есть — вернуть.
3. Нет (промах) — прочитать из базы, положить в кэш со сроком жизни, вернуть.

Приложение само управляет кэшем, в кэш попадает только то, что реально запрашивают.

Другие схемы: **write-through** — при записи обновлять и базу, и кэш сразу; **write-behind** — писать в кэш, а в базу позже пачками (быстро, но можно потерять данные).

### Инвалидация

> В информатике две сложные вещи: инвалидация кэша и придумывание имён.

Способы держать кэш свежим:

- **TTL** — запись сама исчезает через время. Просто, но в течение TTL данные могут быть устаревшими.
- **Удаление при изменении** — после обновления в базе удалить ключ: `await db.SaveChangesAsync(); await cache.RemoveAsync($"product:{id}");`.

Порядок важен. Сначала **сохранить в базу**, потом **удалить** ключ из кэша. Если удалить ключ раньше, параллельный запрос успеет прочитать старое значение из базы и снова положить его в кэш. Удалять надёжнее, чем перезаписывать новым значением: при гонке двух обновлений перезапись может оставить в кэше более старое значение.

Даже при правильном порядке TTL оставляют как страховку: если удаление не случилось (сбой между двумя шагами), запись всё равно когда-нибудь истечёт.

### Ключи

Ключ должен однозначно описывать данные: `product:42`, `catalog:category:7:page:2:lang:ru`. Если ответ зависит от пользователя, языка или прав — это часть ключа, иначе один пользователь увидит данные другого. Удобно добавлять версию: `v2:product:42` — при смене формата данных старые записи просто перестанут читаться.

### Лавина промахов

Популярная запись истекла, и в ту же секунду 1000 запросов получили промах — все пошли в базу с одним тяжёлым запросом. Это **cache stampede** (давка). Защита:

- **одна загрузка на ключ** — остальные запросы ждут результат первого (`Lazy<Task<T>>`, `SemaphoreSlim` на ключ, `HybridCache` делает это сам);
- **случайный разброс TTL** (jitter), чтобы много записей не истекали одновременно;
- **обновление заранее** — фоновая задача обновляет популярные записи до истечения.

### Кэширование отсутствия

Запрос несуществующего товара `product:999999` каждый раз даёт промах и идёт в базу — этим можно нагрузить базу специально. Решение — кэшировать и отсутствие (специальное значение «нет» на короткий срок).

:::level middle

### Согласованность

Кэш и база — две копии, и без распределённой транзакции между ними всегда возможно окно рассогласования. Варианты уменьшить его: удаление ключа после коммита, короткий TTL, оповещение об изменениях через Pub/Sub или события из базы (CDC — чтение журнала изменений). Для данных, где устаревание недопустимо, кэш не используют вовсе.

### Кэш ответов HTTP

`OutputCache` в ASP.NET Core кэширует ответы целиком на сервере (`app.UseOutputCache()`, `[OutputCache(Duration = 60)]`), с тегами для группового сброса. `ResponseCaching` и заголовок `Cache-Control` управляют кэшем браузера и прокси. `ETag` позволяет клиенту спросить «изменилось ли» и получить `304 Not Modified` без тела.

```quiz
id: delete-vs-update
type: choice
prompt: Почему после изменения данных ключ кэша обычно удаляют, а не перезаписывают новым значением?
options:
  - "При гонке двух обновлений перезапись может оставить в кэше более старое значение, а удаление просто вызовет перечитывание"
  - "Перезапись в Redis запрещена"
  - "Удаление быстрее записи"
  - "Так требует IDistributedCache"
answer: 0
explain: |
  Запись A и запись B могут прийти в кэш в обратном порядке. После удаления следующий промах прочитает актуальное значение из базы.
```

:::

```quiz
id: cache-aside-steps
type: parsons
prompt: Соберите метод чтения товара по схеме cache-aside.
lang: csharp
lines:
  - "var cached = await cache.GetStringAsync(key);"
  - "if (cached is not null) return JsonSerializer.Deserialize<Product>(cached);"
  - "var product = await db.Products.FindAsync(id);"
  - "await cache.SetStringAsync(key, JsonSerializer.Serialize(product), options);"
  - "return product;"
explain: |
  Сначала кэш, при промахе — база, затем запись в кэш со сроком жизни.
variants:
  - prompt: Соберите обновление цены товара с правильной инвалидацией кэша.
    lines:
      - "var product = await db.Products.FindAsync(id);"
      - "product!.Price = newPrice;"
      - "await db.SaveChangesAsync();"
      - "await cache.RemoveAsync($\"product:{id}\");"
    explain: |
      Ключ удаляют после сохранения. Если удалить раньше, параллельное чтение может вернуть в кэш старую цену.
```

```quiz
id: invalidation-order
type: choice
prompt: Что может случиться, если удалить ключ из кэша ДО сохранения изменений в базу?
options:
  - "Параллельный запрос получит промах, прочитает старое значение из базы и снова положит его в кэш"
  - "Ничего, порядок не важен"
  - "База откажется сохранять"
  - "Redis выдаст ошибку"
answer: 0
explain: |
  Правильный порядок — сохранить в базу, затем удалить ключ. TTL — страховка на случай сбоя между шагами.
variants:
  - prompt: Ответ API зависит от языка пользователя, а ключ кэша — только catalog:page:1. Что произойдёт?
    options:
      - "Пользователи увидят каталог на языке того, кто первым вызвал промах"
      - "Кэш сам учтёт язык"
      - "Запрос упадёт"
      - "Ничего"
    explain: |
      Всё, от чего зависит ответ, должно входить в ключ: `catalog:page:1:lang:ru`.
```

```quiz
id: stampede
type: choice
prompt: Популярная запись истекла, и тысяча одновременных запросов пошла в базу за одним и тем же. Как это называется и как защититься?
options:
  - "Cache stampede; одна загрузка на ключ (остальные ждут её результат) и разброс TTL"
  - "Утечка памяти; перезапустить приложение"
  - "Deadlock; добавить lock на весь кэш"
  - "Это нормально, защита не нужна"
answer: 0
explain: |
  `HybridCache` в .NET 9 объединяет одновременные загрузки одного ключа сам.
```

::::

::::practice

```quiz
id: cache-task
type: code
lang: csharp
prompt: |
  Допишите `TtlCache` — кэш со сроком жизни, который получает время из `TimeProvider` (в тестах — `ManualTime`). `Set(key, value, ttl)` сохраняет запись. `TryGet(key, out value)` возвращает `false`, если записи нет или её срок истёк (истёк — когда текущее время `>=` момента истечения); истёкшую запись удаляет. `GetOrAdd(key, factory, ttl)` — cache-aside: вернуть из кэша или вызвать `factory()`, сохранить и вернуть; `null` от фабрики не кэшируется. `Remove(key)`. `Count` — число записей, срок которых не истёк.
starter: |
  public class ManualTime : TimeProvider
  {
      private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
      public override DateTimeOffset GetUtcNow() => _now;
      public void Advance(TimeSpan by) => _now += by;
  }

  public class TtlCache
  {
      public TtlCache(TimeProvider time)
      {
      }

      public int Count => throw new NotImplementedException();

      public void Set(string key, string value, TimeSpan ttl)
      {
      }

      public bool TryGet(string key, out string? value)
      {
      }

      public string? GetOrAdd(string key, Func<string?> factory, TimeSpan ttl)
      {
      }

      public void Remove(string key)
      {
      }
  }
tests: |
  var time = new ManualTime();
  var cache = new TtlCache(time);
  int calls = 0;
  string? Load() { calls++; return "v" + calls; }

  Assert.Equal("v1", cache.GetOrAdd("a", Load, TimeSpan.FromMinutes(10)));
  Assert.Equal("v1", cache.GetOrAdd("a", Load, TimeSpan.FromMinutes(10)));
  Assert.Equal(1, calls);

  time.Advance(TimeSpan.FromMinutes(9));
  Assert.True(cache.TryGet("a", out var v));
  Assert.Equal("v1", v);
  time.Advance(TimeSpan.FromMinutes(1));
  Assert.False(cache.TryGet("a", out _));
  Assert.Equal("v2", cache.GetOrAdd("a", Load, TimeSpan.FromMinutes(10)));

  Assert.Null(cache.GetOrAdd("missing", () => null, TimeSpan.FromMinutes(1)));
  Assert.False(cache.TryGet("missing", out _));

  cache.Set("b", "x", TimeSpan.FromSeconds(30));
  Assert.Equal(2, cache.Count);
  time.Advance(TimeSpan.FromSeconds(30));
  Assert.Equal(1, cache.Count);
  cache.Remove("a");
  Assert.Equal(0, cache.Count);
solution: |
  public class ManualTime : TimeProvider
  {
      private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
      public override DateTimeOffset GetUtcNow() => _now;
      public void Advance(TimeSpan by) => _now += by;
  }

  public class TtlCache
  {
      private readonly TimeProvider _time;
      private readonly Dictionary<string, (string Value, DateTimeOffset ExpiresAt)> _entries = new();

      public TtlCache(TimeProvider time)
      {
          _time = time;
      }

      public int Count
      {
          get
          {
              var now = _time.GetUtcNow();
              return _entries.Values.Count(e => now < e.ExpiresAt);
          }
      }

      public void Set(string key, string value, TimeSpan ttl) =>
          _entries[key] = (value, _time.GetUtcNow() + ttl);

      public bool TryGet(string key, out string? value)
      {
          value = null;
          if (!_entries.TryGetValue(key, out var entry)) return false;
          if (_time.GetUtcNow() >= entry.ExpiresAt)
          {
              _entries.Remove(key);
              return false;
          }
          value = entry.Value;
          return true;
      }

      public string? GetOrAdd(string key, Func<string?> factory, TimeSpan ttl)
      {
          if (TryGet(key, out var cached)) return cached;
          var value = factory();
          if (value is not null) Set(key, value, ttl);
          return value;
      }

      public void Remove(string key) => _entries.Remove(key);
  }
explain: |
  Время берётся из `TimeProvider`, поэтому тест проверяет истечение мгновенно, без `Thread.Sleep`. Граница `>=` важна: запись с TTL 10 минут через ровно 10 минут уже недействительна. В реальном кэше истёкшие записи ещё и удаляют фоном, иначе редко читаемые ключи копились бы вечно.
variants:
  - prompt: |
      Допишите `LruCache` — кэш фиксированной ёмкости с вытеснением давно не использованных записей (LRU, как `allkeys-lru` в Redis). `Get(key)` возвращает значение или `null` и делает запись самой свежей. `Put(key, value)` добавляет или обновляет запись и делает её самой свежей; если записей стало больше ёмкости, удаляется самая давно использованная. `Keys` — ключи от самого свежего к самому старому. Ёмкость `<= 0` — `ArgumentOutOfRangeException`. Обе операции — за O(1) (подсказка: `Dictionary` + `LinkedList`).
    starter: |
      public class LruCache
      {
          public LruCache(int capacity)
          {
          }

          public string? Get(string key)
          {
          }

          public void Put(string key, string value)
          {
          }

          public List<string> Keys => throw new NotImplementedException();
      }
    tests: |
      var lru = new LruCache(2);
      lru.Put("a", "1");
      lru.Put("b", "2");
      Assert.Equal("1", lru.Get("a"));
      lru.Put("c", "3");
      Assert.Null(lru.Get("b"));
      Assert.Equal(new List<string> { "c", "a" }, lru.Keys);
      lru.Put("a", "10");
      lru.Put("d", "4");
      Assert.Equal(new List<string> { "d", "a" }, lru.Keys);
      Assert.Equal("10", lru.Get("a"));
      Assert.Throws<ArgumentOutOfRangeException>(() => new LruCache(0));

      var big = new LruCache(1000);
      for (int i = 0; i < 200000; i++) big.Put("k" + (i % 1500), "v");
      Assert.Equal(1000, big.Keys.Count);
    solution: |
      public class LruCache
      {
          private readonly int _capacity;
          private readonly Dictionary<string, LinkedListNode<(string Key, string Value)>> _map = new();
          private readonly LinkedList<(string Key, string Value)> _order = new();

          public LruCache(int capacity)
          {
              if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
              _capacity = capacity;
          }

          public string? Get(string key)
          {
              if (!_map.TryGetValue(key, out var node)) return null;
              _order.Remove(node);
              _order.AddFirst(node);
              return node.Value.Value;
          }

          public void Put(string key, string value)
          {
              if (_map.TryGetValue(key, out var existing))
              {
                  _order.Remove(existing);
              }
              else if (_map.Count == _capacity)
              {
                  var oldest = _order.Last!;
                  _order.RemoveLast();
                  _map.Remove(oldest.Value.Key);
              }
              var node = _order.AddFirst((key, value));
              _map[key] = node;
          }

          public List<string> Keys => _order.Select(x => x.Key).ToList();
      }
    explain: |
      Словарь даёт поиск узла за O(1), двусвязный список — перемещение узла в начало и удаление последнего за O(1). Это частая задача на собеседованиях и реальный механизм вытеснения в кэшах.
```

```quiz
id: stampede-task
type: code
lang: csharp
prompt: |
  Допишите `SingleFlight` — защиту от лавины промахов. `GetAsync(key, loader)`: если для ключа уже идёт загрузка, вернуть ту же задачу, а не запускать `loader` повторно; когда загрузка завершилась (успешно или с ошибкой), ключ освобождается, и следующий вызов запустит новую загрузку. `InFlight` — число ключей, загрузка которых идёт сейчас. В тестах загрузку держит `TaskCompletionSource`.
starter: |
  public class SingleFlight
  {
      public int InFlight => throw new NotImplementedException();

      public Task<string> GetAsync(string key, Func<Task<string>> loader)
      {
      }
  }
tests: |
  var flight = new SingleFlight();
  int calls = 0;
  var gate = new TaskCompletionSource<string>();
  Task<string> Load() { calls++; return gate.Task; }

  var t1 = flight.GetAsync("p:1", Load);
  var t2 = flight.GetAsync("p:1", Load);
  var t3 = flight.GetAsync("p:2", () => Task.FromResult("other"));
  Assert.Equal(1, calls);
  Assert.Equal(1, flight.InFlight);
  Assert.Equal("other", await t3);

  gate.SetResult("product");
  Assert.Equal("product", await t1);
  Assert.Equal("product", await t2);
  Assert.Equal(0, flight.InFlight);

  var failing = new TaskCompletionSource<string>();
  var f = flight.GetAsync("p:1", () => failing.Task);
  failing.SetException(new TimeoutException());
  await Assert.ThrowsAsync<TimeoutException>(() => f);
  Assert.Equal(0, flight.InFlight);

  calls = 0;
  gate = new TaskCompletionSource<string>();
  gate.SetResult("fresh");
  Assert.Equal("fresh", await flight.GetAsync("p:1", Load));
  Assert.Equal(1, calls);
solution: |
  public class SingleFlight
  {
      private readonly Dictionary<string, Task<string>> _running = new();

      public int InFlight => _running.Count;

      public Task<string> GetAsync(string key, Func<Task<string>> loader)
      {
          if (_running.TryGetValue(key, out var running)) return running;
          var task = Run(key, loader);
          if (!task.IsCompleted) _running[key] = task;
          return task;
      }

      private async Task<string> Run(string key, Func<Task<string>> loader)
      {
          try
          {
              return await loader();
          }
          finally
          {
              _running.Remove(key);
          }
      }
  }
explain: |
  Все одновременные запросы ключа получают одну и ту же задачу, поэтому база получит один запрос вместо тысячи. Ключ освобождается в `finally` — и после ошибки тоже, иначе одна неудачная загрузка навсегда «отравила» бы ключ. Если загрузка завершилась синхронно, задачу не запоминают: `finally` уже отработал. В многопоточном сервере словарь заменили бы на `ConcurrentDictionary` с `Lazy<Task<T>>`.
variants:
  - prompt: |
      Допишите `RateLimiter` — ограничение частоты запросов в духе Redis-счётчика `INCR` с `EXPIRE` (фиксированное окно). Конструктор — `(TimeProvider time, int limit, TimeSpan window)`. `TryAcquire(clientId)`: окно клиента начинается с его первого запроса; в пределах окна разрешено не больше `limit` запросов, сверх — `false`; когда окно закончилось (текущее время `>=` начало + длина окна), следующий запрос открывает новое окно. `Remaining(clientId)` — сколько запросов ещё можно сделать в текущем окне (у клиента без активного окна — `limit`). Отклонённые запросы не учитываются.
    starter: |
      public class ManualTime : TimeProvider
      {
          private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
          public override DateTimeOffset GetUtcNow() => _now;
          public void Advance(TimeSpan by) => _now += by;
      }

      public class RateLimiter
      {
          public RateLimiter(TimeProvider time, int limit, TimeSpan window)
          {
          }

          public bool TryAcquire(string clientId)
          {
          }

          public int Remaining(string clientId)
          {
          }
      }
    tests: |
      var time = new ManualTime();
      var limiter = new RateLimiter(time, 3, TimeSpan.FromMinutes(1));

      Assert.Equal(3, limiter.Remaining("ann"));
      Assert.True(limiter.TryAcquire("ann"));
      time.Advance(TimeSpan.FromSeconds(30));
      Assert.True(limiter.TryAcquire("ann"));
      Assert.True(limiter.TryAcquire("ann"));
      Assert.False(limiter.TryAcquire("ann"));
      Assert.Equal(0, limiter.Remaining("ann"));
      Assert.True(limiter.TryAcquire("bob"));

      time.Advance(TimeSpan.FromSeconds(30));
      Assert.Equal(3, limiter.Remaining("ann"));
      Assert.True(limiter.TryAcquire("ann"));
      Assert.Equal(2, limiter.Remaining("ann"));
      Assert.Equal(2, limiter.Remaining("bob"));
    solution: |
      public class ManualTime : TimeProvider
      {
          private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
          public override DateTimeOffset GetUtcNow() => _now;
          public void Advance(TimeSpan by) => _now += by;
      }

      public class RateLimiter
      {
          private readonly TimeProvider _time;
          private readonly int _limit;
          private readonly TimeSpan _window;
          private readonly Dictionary<string, (DateTimeOffset Start, int Count)> _clients = new();

          public RateLimiter(TimeProvider time, int limit, TimeSpan window)
          {
              _time = time;
              _limit = limit;
              _window = window;
          }

          private (DateTimeOffset Start, int Count)? Active(string clientId)
          {
              if (!_clients.TryGetValue(clientId, out var state)) return null;
              if (_time.GetUtcNow() >= state.Start + _window)
              {
                  _clients.Remove(clientId);
                  return null;
              }
              return state;
          }

          public bool TryAcquire(string clientId)
          {
              var state = Active(clientId) ?? (_time.GetUtcNow(), 0);
              if (state.Count >= _limit) return false;
              _clients[clientId] = (state.Start, state.Count + 1);
              return true;
          }

          public int Remaining(string clientId) => _limit - (Active(clientId)?.Count ?? 0);
      }
    explain: |
      В Redis то же делают двумя командами: `INCR rate:ann` и, если вернулась 1, `EXPIRE rate:ann 60`. Ключ с TTL сам исчезнет, когда окно закончится. В ASP.NET Core есть встроенный `AddRateLimiter` с фиксированным, скользящим окном и «ведром токенов».
```

::::

::::traps

- **Кэш — копия, не источник истины**: недоступный кэш не должен ронять приложение.
- **`IMemoryCache` у каждого экземпляра свой.**
- **`IMemoryCache` хранит ссылку**: изменение полученного объекта меняет кэш.
- **Сначала сохранить в базу, потом удалить ключ**; удалять лучше, чем перезаписывать; TTL — страховка.
- **Всё, от чего зависит ответ, — в ключе** (пользователь, язык, права).
- **Скользящий срок без абсолютного** — запись может жить вечно.
- **Лавина промахов** — одна загрузка на ключ и разброс TTL.
- **`INCR` вместо GET + SET** — атомарно.

::::

::::summary

```quiz
id: caching-recall
type: recall
prompt: Как устроено кэширование в .NET-приложении и какие у него проблемы?
answer: |
  **Зачем:** часто читаемое, редко меняемое, дорогое; цена — устаревшие данные. Не кэшировать то, где устаревание недопустимо.
  **Уровни:** браузер/CDN (`Cache-Control`, `ETag`), `IMemoryCache` (процесс, свой у каждого экземпляра, по ссылке, абсолютный/скользящий срок, `SizeLimit`), распределённый `IDistributedCache`/Redis (общий, сериализация), `HybridCache` (.NET 9, два уровня, защита от давки).
  **Redis:** в памяти, типы (строки, хеши, списки, множества, sorted set), TTL, атомарные команды (`INCR`), `NX` для блокировок, Pub/Sub, RDB/AOF, `maxmemory-policy` (LRU). Недоступен — работать через базу. StackExchange.Redis: одно подключение (singleton).
  **Схемы:** cache-aside (кэш → промах → база → кэш), write-through, write-behind.
  **Инвалидация:** TTL + удаление после сохранения в базу; удалять, а не перезаписывать; ключ включает всё, от чего зависит ответ; версия в ключе.
  **Проблемы:** stampede (одна загрузка на ключ, jitter, обновление заранее), кэширование отсутствия, рассогласование экземпляров.
  **Middle:** окно рассогласования, Pub/Sub или CDC для сброса, OutputCache и ETag.
```

::::

::::test

```quiz
id: test-cache-tradeoff
type: choice
part: "Зачем и где кэшировать"
prompt: Какую цену платят за кэширование?
options:
  - "Возможные устаревшие данные и сложность их обновления"
  - "Кэш всегда замедляет приложение"
  - "Кэш занимает место в базе данных"
  - "Никакой"
answer: 0
explain: |
  Пока копия в кэше, исходные данные могут измениться.
```

```quiz
id: test-memory-reference
type: choice
part: "Зачем и где кэшировать"
prompt: Вы получили объект из IMemoryCache и изменили его свойство. Что произошло с закэшированной записью?
options:
  - "Она тоже изменилась: IMemoryCache хранит ссылку на тот же объект"
  - "Ничего, кэш хранит копию"
  - "Запись удалилась"
  - "Возникло исключение"
answer: 0
explain: |
  В распределённом кэше было бы иначе: там лежит сериализованная копия.
```

```quiz
id: test-sliding-forever
type: choice
part: "Зачем и где кэшировать"
prompt: У записи только скользящий срок 5 минут, а её читают каждую минуту. Когда она обновится из базы?
options:
  - "Никогда, пока её читают: срок продлевается при каждом обращении"
  - "Через 5 минут"
  - "Через минуту"
  - "При перезапуске Redis"
answer: 0
explain: |
  Поэтому скользящий срок сочетают с абсолютным.
```

```quiz
id: test-browser-cache
type: choice
part: "Зачем и где кэшировать"
prompt: Какой HTTP-механизм позволяет клиенту спросить «изменился ли ресурс» и получить ответ без тела?
options:
  - "ETag и ответ 304 Not Modified"
  - "Код 201 Created"
  - "Заголовок Authorization"
  - "Метод OPTIONS"
answer: 0
explain: |
  Клиент присылает `If-None-Match` с прошлым ETag, сервер отвечает 304, если ничего не изменилось.
```

```quiz
id: test-redis-types
type: choice
part: "Redis"
prompt: Какой тип данных Redis подходит для таблицы лидеров с сортировкой по очкам?
options:
  - "Отсортированное множество (ZADD, ZRANGE)"
  - "Строка"
  - "Список"
  - "Хеш"
answer: 0
explain: |
  Sorted set хранит элементы с оценкой и выдаёт их по порядку.
```

```quiz
id: test-redis-lock
type: choice
part: "Redis"
prompt: Что делает команда SET lock:job worker1 NX EX 30?
options:
  - "Устанавливает ключ, только если его ещё нет, со сроком жизни 30 секунд — простая распределённая блокировка"
  - "Удаляет ключ через 30 секунд"
  - "Увеличивает счётчик на 30"
  - "Блокирует весь Redis на 30 секунд"
answer: 0
explain: |
  Кто первым установил ключ — тот и держит блокировку. TTL освободит её, если владелец упал.
```

```quiz
id: test-multiplexer
type: choice
part: "Redis"
prompt: Как правильно регистрировать IConnectionMultiplexer из StackExchange.Redis в DI?
options:
  - "Как singleton: одно подключение на всё приложение"
  - "Как transient: новое подключение на каждый вызов"
  - "Как scoped: одно на запрос"
  - "Не регистрировать, создавать в каждом методе"
answer: 0
explain: |
  Подключение дорогое и потокобезопасное, его переиспользуют.
```

```quiz
id: test-distributed-serialize
type: choice
part: "Redis"
prompt: Что хранит IDistributedCache?
options:
  - "Массивы байтов: объекты нужно сериализовать, например в JSON"
  - "Ссылки на объекты в памяти"
  - "Только числа"
  - "Таблицы базы данных"
answer: 0
explain: |
  Поэтому изменение полученного объекта не влияет на кэш.
```

```quiz
id: test-write-behind
type: choice
part: "Стратегии и проблемы"
prompt: Чем рискует схема write-behind (запись в кэш, в базу — позже)?
options:
  - "Потерей данных, если кэш упадёт до записи в базу"
  - "Медленным чтением"
  - "Невозможностью использовать TTL"
  - "Ничем"
answer: 0
explain: |
  Она быстрая, но подходит только там, где потеря части данных допустима.
```

```quiz
id: test-null-caching
type: choice
part: "Стратегии и проблемы"
prompt: Злоумышленник запрашивает тысячи несуществующих id, и каждый запрос идёт в базу. Что поможет?
options:
  - "Кэшировать отсутствие на короткий срок"
  - "Увеличить TTL существующих записей"
  - "Отключить кэш"
  - "Ничего не поможет"
answer: 0
explain: |
  Промах по несуществующему ключу без кэширования отсутствия всегда доходит до базы. Дополнительно помогает ограничение частоты запросов.
```

```quiz
id: test-jitter
type: choice
part: "Стратегии и проблемы"
prompt: Зачем к TTL записей добавляют случайный разброс?
options:
  - "Чтобы множество записей, созданных одновременно, не истекало в один момент и не вызывало лавину запросов в базу"
  - "Чтобы записи жили дольше"
  - "Для безопасности"
  - "Так требует Redis"
answer: 0
explain: |
  Например, TTL 10 минут ± 1 минута.
```

```quiz
id: test-key-version
type: choice
part: "Стратегии и проблемы"
prompt: Зачем в ключе кэша версия, например v2:product:42?
options:
  - "При смене формата данных старые записи просто перестают читаться, и не нужно чистить кэш"
  - "Redis требует версию"
  - "Чтобы ключ был длиннее"
  - "Для сортировки"
answer: 0
explain: |
  Старые записи истекут сами по TTL.
```

```quiz
id: test-cdc
type: choice
part: "Стратегии и проблемы"
level: middle
prompt: Как уменьшить окно рассогласования кэша и базы, если изменения в базу вносят разные сервисы?
options:
  - "Сбрасывать кэш по событиям об изменениях (Pub/Sub, CDC — чтение журнала изменений базы)"
  - "Увеличить TTL"
  - "Выключить базу данных"
  - "Это невозможно"
answer: 0
explain: |
  Тогда сброс не зависит от того, какой код изменил данные.
```

```quiz
id: test-output-cache
type: choice
part: "Стратегии и проблемы"
level: middle
prompt: Что делает OutputCache в ASP.NET Core?
options:
  - "Кэширует ответы эндпоинтов целиком на сервере, с возможностью сброса по тегам"
  - "Кэширует запросы к базе"
  - "Хранит сессии"
  - "Сжимает ответы"
answer: 0
explain: |
  Подключается `AddOutputCache()` и `UseOutputCache()`, настраивается атрибутом или политиками.
```

::::
