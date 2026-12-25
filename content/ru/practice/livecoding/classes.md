---
id: practice.livecoding.classes
title: Классы и состояние на live coding
level: junior
tracks: [backend, fullstack]
minutes: 55
order: 4
requires: [practice.livecoding.collections]
quickCheck: [api-first, invariant-guard, lru-structures, inject-clock]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-class
type: choice
prompt: "Задача: «напишите класс кэша на N элементов». С чего лучше начать?"
options:
  - "Договориться об API: какие методы, что возвращает чтение отсутствующего ключа, что вытесняется при переполнении"
  - "Сразу выбрать коллекцию и писать"
  - "Написать интерфейс ICache с десятью методами"
  - "Спросить, можно ли взять готовую библиотеку, и закончить"
answer: 0
explain: |
  В задачах «напишите класс» первым делом согласуют поведение снаружи. Внутреннее устройство выбирают под него.
```

::::

::::part Проектирование класса

### API раньше устройства

В задаче «напишите класс» интервьюер проверяет, как вы думаете о **контракте**. До кода ответьте на вопросы:

- какие методы и с какими сигнатурами: `Get(key)`, `Put(key, value)`;
- что при отсутствии: исключение, `null`, `bool TryGet(key, out value)`;
- что при неверных аргументах: отрицательная ёмкость, `null`-ключ;
- что при переполнении, повторной вставке, удалении несуществующего;
- нужна ли потокобезопасность.

Шаблон `TryGet` из BCL (`Dictionary.TryGetValue`, `int.TryParse`) — хороший ответ, когда отсутствие — нормальная ситуация.

### Инварианты и защита

**Инвариант** — условие, которое верно всегда, между любыми вызовами: «элементов не больше ёмкости», «баланс не отрицательный». Класс обеспечивает его сам:

- проверяет аргументы в конструкторе и методах (`ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity)`);
- прячет состояние: поля `private`, наружу — только чтение (`IReadOnlyList`, `Count`);
- не отдаёт наружу внутренние изменяемые коллекции, иначе вызывающий код сломает инвариант мимо методов.

### Сложность операций

Скажите, сколько стоит каждая операция, и выберите структуры под это. «`Get` и `Put` за O(1)» — типичное требование, и именно оно заставляет комбинировать коллекции.

### Минимум, но законченный

Не стройте иерархию интерфейсов, фабрик и обобщений ради будущего. Один класс с понятными методами, проверками и парой слов о том, как его расширить, лучше «архитектуры» без работающего кода. Обобщение `<TKey, TValue>` уместно, если стоит одну строку.

```quiz
id: api-first
type: choice
prompt: "Метод Get кэша вызывается с ключом, которого нет. Какое поведение удобнее всего для вызывающего кода, если отсутствие — обычная ситуация?"
options:
  - "bool TryGet(key, out value): без исключений и без путаницы с null-значениями"
  - "Бросать Exception"
  - "Возвращать случайное значение"
  - "Добавлять ключ со значением по умолчанию"
answer: 0
explain: |
  Исключения — для неожиданных ситуаций. `null` неоднозначен, если `null` можно положить в кэш как значение.
variants:
  - prompt: "Метод Withdraw счёта вызван с суммой больше баланса. Что разумнее, если по правилам такая операция запрещена?"
    options:
      - "Бросить InvalidOperationException и не менять баланс"
      - "Уйти в минус молча"
      - "Списать сколько есть"
      - "Вернуть -1 и списать"
    explain: |
      Инвариант «баланс не отрицательный» защищает сам класс: проверка до изменения состояния.
```

```quiz
id: invariant-guard
type: find-bug
prompt: "Класс должен гарантировать, что в очереди не больше Capacity элементов. Какая строка позволяет обойти это правило снаружи?"
code: |
  public class BoundedQueue
  {
      private readonly Queue<int> _items = new();
      public int Capacity { get; }
      public Queue<int> Items => _items;

      public BoundedQueue(int capacity) => Capacity = capacity;

      public void Add(int value)
      {
          if (_items.Count == Capacity)
              _items.Dequeue();
          _items.Enqueue(value);
      }
  }
answer: 5
explain: |
  Свойство отдаёт внутреннюю очередь, и вызывающий код может сделать `Items.Enqueue` сколько угодно раз мимо проверки. Наружу отдают `Count` или копию/`IReadOnlyCollection<int>`. Ещё стоило бы проверить `capacity > 0` в конструкторе.
```

```quiz
id: over-engineering
type: choice
prompt: "Что интервьюер оценит выше за 30 минут на задачу «класс счётчика посещений»?"
options:
  - "Один понятный класс с проверками, тестовым примером и словами о том, как его расширить"
  - "Интерфейс, абстрактная фабрика, три слоя и незаконченная реализация"
  - "Код без проверок аргументов, зато короткий"
  - "Обсуждение того, какие фреймворки лучше"
answer: 0
explain: |
  Законченное простое решение показывает больше, чем незаконченная «архитектура».
```

::::

::::part Комбинация структур

### Кэш LRU

**LRU** (least recently used) — кэш фиксированной ёмкости, который при переполнении выбрасывает элемент, к которому дольше всех не обращались. Требование — `Get` и `Put` за O(1).

- `Dictionary` находит элемент по ключу за O(1), но не знает порядок обращений.
- `LinkedList` хранит порядок: недавние — в начале, давние — в конце. Переставить узел в начало и удалить последний — O(1), **если узел уже найден**.

Поэтому словарь хранит не значение, а **узел списка**:

```text
Dictionary: key → LinkedListNode(key, value)
LinkedList: [свежий] ⇄ ... ⇄ [давний]

Get(k):  узел = dict[k]; переместить в начало; вернуть значение
Put(k):  есть — обновить и в начало;
         нет — если полон, удалить последний узел (и его ключ из dict); добавить в начало
```

В узле хранят и ключ: при вытеснении последнего узла нужно удалить его ключ из словаря.

### Хранилище с транзакциями

Ещё одна популярная задача — словарь «ключ → значение» с командами `Begin`, `Commit`, `Rollback`, причём транзакции бывают вложенными. Решение — **стек изменений**: каждая транзакция запоминает старые значения ключей, которые меняла (или отметку «ключа не было»). `Rollback` возвращает их, `Commit` сливает запись в родительскую транзакцию (или просто выбрасывает, если она последняя).

### Счётчик по скользящему окну

«Не больше N запросов за T секунд» — очередь времён: перед проверкой снимаем с начала всё, что старше `now - T`, затем сравниваем `Count` с лимитом. Каждое время добавляется и снимается один раз — амортизированно O(1).

```quiz
id: lru-structures
type: choice
prompt: "Почему в кэше LRU словарь хранит узел LinkedListNode, а не само значение?"
options:
  - "Чтобы за O(1) найти узел и переставить его в начало списка, без поиска по списку"
  - "Так экономится память"
  - "LinkedList не умеет хранить значения"
  - "Чтобы словарь был отсортирован"
answer: 0
explain: |
  Поиск узла в `LinkedList` по значению — O(n). Ссылка на узел из словаря убирает этот поиск.
variants:
  - prompt: "Зачем в узле кэша LRU хранить ключ, а не только значение?"
    options:
      - "При вытеснении последнего узла нужно удалить его запись из словаря, а для этого нужен ключ"
      - "Чтобы узел был больше"
      - "Ключ нужен для сортировки списка"
      - "Это не нужно"
    explain: |
      Без ключа пришлось бы искать в словаре запись по значению — O(n).
```

```quiz
id: lru-order
type: input
prompt: "Кэш LRU ёмкостью 2. Операции: Put(a), Put(b), Get(a), Put(c). Какой ключ вытеснен?"
answer: "b"
explain: |
  После `Get(a)` недавним стал `a`, давним — `b`. `Put(c)` переполняет кэш и вытесняет `b`.
variants:
  - prompt: "Кэш LRU ёмкостью 2. Операции: Put(a), Put(b), Put(a) с новым значением, Put(c). Какой ключ вытеснен?"
    answer: "b"
    explain: |
      Обновление `a` тоже считается обращением и переносит его в начало. Давним остаётся `b`.
```

```quiz
id: tx-rollback
type: choice
prompt: "Хранилище с транзакциями: Set(x, 1), Begin, Set(x, 2), Begin, Set(x, 3), Rollback. Чему равно x?"
options:
  - "2: откатывается только внутренняя транзакция"
  - "1"
  - "3"
  - "Ключ удаляется"
answer: 0
explain: |
  Каждая транзакция помнит старые значения своих изменений: внутренняя запомнила `x = 2` и вернула его.
```

::::

::::part Время и тестируемость

### Не читайте часы внутри логики

Класс, который сам вызывает `DateTime.UtcNow`, трудно тестировать: чтобы проверить окно в 60 секунд, тест должен ждать минуту. Решение — **внедрить источник времени**:

```csharp
public class RateLimiter(int limit, TimeSpan window, Func<DateTime> now)
{
    private readonly Queue<DateTime> _hits = new();

    public bool TryAcquire()
    {
        var t = now();
        while (_hits.Count > 0 && _hits.Peek() <= t - window)
            _hits.Dequeue();
        if (_hits.Count >= limit)
            return false;
        _hits.Enqueue(t);
        return true;
    }
}
```

В тесте передают `() => fakeTime` и двигают `fakeTime` вручную. В .NET 8+ для этого есть стандартный `TimeProvider` (и `FakeTimeProvider` в тестах); на собеседовании подойдёт и `Func<DateTime>`.

### Границы окна

Решите и скажите вслух, входит ли граница: запрос ровно `window` назад ещё считается? В коде выше `<=` выбрасывает его — окно полуоткрытое `(t - window, t]`. Тест на ровную границу — то, что интервьюер обычно проверяет.

### UTC

Для интервалов и хранения используют `DateTime.UtcNow` (или `DateTimeOffset`): местное время прыгает при переходе на летнее время, и «окно в час» может оказаться двумя часами.

:::level middle

### Потокобезопасность

Если интервьюер спрашивает «а если вызывают из разных потоков?», ответ зависит от состояния. Для LRU и ограничителя запросов несколько коллекций меняются согласованно, поэтому `ConcurrentDictionary` не спасёт: нужна одна блокировка `lock` вокруг всей операции. Это просто и корректно; оптимизации (шардирование по ключу, `ReaderWriterLockSlim`) — следующий шаг, если блокировка станет узким местом. В распределённой системе (несколько серверов) лимит хранят во внешнем хранилище, например в Redis.

```quiz
id: concurrent-lru
type: choice
prompt: "Почему для потокобезопасного LRU мало заменить Dictionary на ConcurrentDictionary?"
options:
  - "Операция меняет и словарь, и список; их нужно менять вместе под одной блокировкой, иначе состояние рассогласуется"
  - "ConcurrentDictionary медленнее"
  - "ConcurrentDictionary не поддерживает ключи-строки"
  - "Этого достаточно"
answer: 0
explain: |
  Потокобезопасность отдельных коллекций не делает потокобезопасной операцию из нескольких шагов.
```

:::

```quiz
id: inject-clock
type: choice
prompt: "Как протестировать ограничитель «5 запросов в минуту», не дожидаясь минуты в тесте?"
options:
  - "Передать источник времени в конструктор (Func<DateTime> или TimeProvider) и в тесте двигать время вручную"
  - "Thread.Sleep(60000) в тесте"
  - "Не тестировать время"
  - "Поменять системное время компьютера"
answer: 0
explain: |
  Внедрённая зависимость делает класс детерминированным в тестах.
```

```quiz
id: window-boundary
type: input
prompt: "Ограничитель: limit = 2, window = 10 секунд; запрос выбрасывается из окна, если он был ровно window назад или раньше, запрещённые запросы не учитываются. Запросы приходят в секунды 0, 5, 10, 12. Сколько из них разрешено?"
answer: "3"
explain: |
  0 и 5 разрешены. В 10 запрос из 0 уже выброшен (ровно 10 секунд назад), в окне только 5 — разрешено. В 12 в окне 5 и 10 — лимит исчерпан.
```

```quiz
id: utc-why
type: choice
prompt: "Почему в ограничителе запросов берут DateTime.UtcNow, а не DateTime.Now?"
options:
  - "Местное время сдвигается при переходе на летнее время, и интервалы считаются неверно"
  - "UtcNow быстрее"
  - "Now не существует"
  - "Разницы нет"
answer: 0
explain: |
  UTC монотоннее местного времени (хотя для замера интервалов строго монотонен только `Stopwatch`).
```

::::

::::practice

```quiz
id: lru-task
type: code
lang: csharp
prompt: |
  Допишите класс `LruCache`: кэш ёмкостью `capacity` с операциями за O(1). `TryGet` возвращает `true` и значение, если ключ есть, и делает его самым недавним. `Put` добавляет или обновляет значение (тоже делает ключ самым недавним); если кэш переполнен — вытесняет ключ, к которому дольше всех не обращались. `Count` — число элементов. Ёмкость меньше 1 — `ArgumentOutOfRangeException`.
starter: |
  public class LruCache
  {
      public LruCache(int capacity)
      {
      }

      public int Count => 0;

      public bool TryGet(string key, out int value)
      {
      }

      public void Put(string key, int value)
      {
      }
  }
tests: |
  var cache = new LruCache(2);
  cache.Put("a", 1);
  cache.Put("b", 2);
  Assert.True(cache.TryGet("a", out var a) && a == 1);
  cache.Put("c", 3);
  Assert.False(cache.TryGet("b", out _));
  Assert.Equal(2, cache.Count);
  cache.Put("a", 10);
  cache.Put("d", 4);
  Assert.False(cache.TryGet("c", out _));
  Assert.True(cache.TryGet("a", out var a2) && a2 == 10);
  Assert.True(cache.TryGet("d", out var d) && d == 4);
  Assert.Throws<ArgumentOutOfRangeException>(() => new LruCache(0));
  var one = new LruCache(1);
  one.Put("x", 1);
  one.Put("y", 2);
  Assert.False(one.TryGet("x", out _));
  Assert.Equal(1, one.Count);
  var big = new LruCache(1000);
  for (int i = 0; i < 30_000; i++)
  {
      big.Put("k" + (i % 1500), i);
      big.TryGet("k" + (i % 700), out _);
  }
  Assert.Equal(1000, big.Count);
solution: |
  public class LruCache
  {
      private readonly int _capacity;
      private readonly Dictionary<string, LinkedListNode<(string Key, int Value)>> _map = new();
      private readonly LinkedList<(string Key, int Value)> _order = new();

      public LruCache(int capacity)
      {
          ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
          _capacity = capacity;
      }

      public int Count => _map.Count;

      public bool TryGet(string key, out int value)
      {
          if (!_map.TryGetValue(key, out var node))
          {
              value = 0;
              return false;
          }
          _order.Remove(node);
          _order.AddFirst(node);
          value = node.Value.Value;
          return true;
      }

      public void Put(string key, int value)
      {
          if (_map.TryGetValue(key, out var node))
          {
              node.Value = (key, value);
              _order.Remove(node);
              _order.AddFirst(node);
              return;
          }
          if (_map.Count == _capacity)
          {
              var last = _order.Last!;
              _order.RemoveLast();
              _map.Remove(last.Value.Key);
          }
          _map[key] = _order.AddFirst((key, value));
      }
  }
explain: |
  Словарь хранит узлы списка, поэтому найти и переставить элемент — O(1). В начале списка самые недавние, в конце — кандидат на вытеснение. Ключ хранится в узле, чтобы при вытеснении удалить запись из словаря. Обновление существующего ключа не вытесняет ничего.
variants:
  - prompt: |
      Допишите класс `TxStore`: хранилище «ключ → число» с вложенными транзакциями. `Set` и `Delete` меняют значение, `TryGet` читает. `Begin` открывает транзакцию (может быть вложенной). `Rollback` отменяет все изменения последней открытой транзакции, `Commit` закрывает её, сохраняя изменения (они станут частью внешней транзакции, если она есть). `Rollback` или `Commit` без открытой транзакции — `InvalidOperationException`.
    starter: |
      public class TxStore
      {
          public void Set(string key, int value)
          {
          }

          public void Delete(string key)
          {
          }

          public bool TryGet(string key, out int value)
          {
          }

          public void Begin()
          {
          }

          public void Commit()
          {
          }

          public void Rollback()
          {
          }
      }
    tests: |
      var s = new TxStore();
      s.Set("x", 1);
      s.Begin();
      s.Set("x", 2);
      s.Set("y", 5);
      s.Begin();
      s.Set("x", 3);
      s.Delete("y");
      s.Rollback();
      Assert.True(s.TryGet("x", out var x) && x == 2);
      Assert.True(s.TryGet("y", out var y) && y == 5);
      s.Begin();
      s.Set("x", 4);
      s.Commit();
      Assert.True(s.TryGet("x", out var x2) && x2 == 4);
      s.Rollback();
      Assert.True(s.TryGet("x", out var x3) && x3 == 1);
      Assert.False(s.TryGet("y", out _));
      Assert.Throws<InvalidOperationException>(() => s.Rollback());
      Assert.Throws<InvalidOperationException>(() => s.Commit());
      s.Begin();
      s.Set("z", 1);
      s.Set("z", 2);
      s.Rollback();
      Assert.False(s.TryGet("z", out _));
    solution: |
      public class TxStore
      {
          private readonly Dictionary<string, int> _data = new();
          private readonly Stack<Dictionary<string, int?>> _undo = new();

          public void Set(string key, int value)
          {
              Remember(key);
              _data[key] = value;
          }

          public void Delete(string key)
          {
              Remember(key);
              _data.Remove(key);
          }

          public bool TryGet(string key, out int value) => _data.TryGetValue(key, out value);

          public void Begin() => _undo.Push(new Dictionary<string, int?>());

          public void Commit()
          {
              if (_undo.Count == 0)
                  throw new InvalidOperationException("Нет открытой транзакции");
              var inner = _undo.Pop();
              if (_undo.Count > 0)
              {
                  var outer = _undo.Peek();
                  foreach (var (key, old) in inner)
                      outer.TryAdd(key, old);
              }
          }

          public void Rollback()
          {
              if (_undo.Count == 0)
                  throw new InvalidOperationException("Нет открытой транзакции");
              foreach (var (key, old) in _undo.Pop())
              {
                  if (old is int value)
                      _data[key] = value;
                  else
                      _data.Remove(key);
              }
          }

          private void Remember(string key)
          {
              if (_undo.Count == 0)
                  return;
              var log = _undo.Peek();
              if (!log.ContainsKey(key))
                  log[key] = _data.TryGetValue(key, out var old) ? old : null;
          }
      }
    explain: |
      Каждая транзакция хранит значения ключей **до первого** изменения в ней (`null` — ключа не было). `Rollback` возвращает их. `Commit` переносит журнал во внешнюю транзакцию через `TryAdd`: если внешняя уже помнит ключ, её более старое значение важнее. Без транзакций журнал не ведётся.
```

```quiz
id: limiter-task
type: code
lang: csharp
prompt: |
  Допишите класс `RateLimiter`: он разрешает не больше `limit` вызовов `TryAcquire` за любое окно длиной `window`. Время берётся из переданной функции `now`. Вызов, который был ровно `window` назад или раньше, уже не считается. Запрещённый вызов не учитывается в лимите. Аргументы `limit < 1` или `window <= TimeSpan.Zero` — `ArgumentOutOfRangeException`.
starter: |
  public class RateLimiter
  {
      public RateLimiter(int limit, TimeSpan window, Func<DateTime> now)
      {
      }

      public bool TryAcquire()
      {
      }
  }
tests: |
  var t = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
  var limiter = new RateLimiter(2, TimeSpan.FromSeconds(10), () => t);
  Assert.True(limiter.TryAcquire());
  t = t.AddSeconds(5);
  Assert.True(limiter.TryAcquire());
  Assert.False(limiter.TryAcquire());
  t = t.AddSeconds(5);
  Assert.True(limiter.TryAcquire());
  t = t.AddSeconds(2);
  Assert.False(limiter.TryAcquire());
  t = t.AddSeconds(3);
  Assert.True(limiter.TryAcquire());
  t = t.AddHours(1);
  Assert.True(limiter.TryAcquire());
  Assert.True(limiter.TryAcquire());
  Assert.False(limiter.TryAcquire());
  Assert.Throws<ArgumentOutOfRangeException>(() => new RateLimiter(0, TimeSpan.FromSeconds(1), () => t));
  Assert.Throws<ArgumentOutOfRangeException>(() => new RateLimiter(1, TimeSpan.Zero, () => t));
solution: |
  public class RateLimiter
  {
      private readonly int _limit;
      private readonly TimeSpan _window;
      private readonly Func<DateTime> _now;
      private readonly Queue<DateTime> _hits = new();

      public RateLimiter(int limit, TimeSpan window, Func<DateTime> now)
      {
          ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
          if (window <= TimeSpan.Zero)
              throw new ArgumentOutOfRangeException(nameof(window));
          _limit = limit;
          _window = window;
          _now = now;
      }

      public bool TryAcquire()
      {
          var t = _now();
          while (_hits.Count > 0 && _hits.Peek() <= t - _window)
              _hits.Dequeue();
          if (_hits.Count >= _limit)
              return false;
          _hits.Enqueue(t);
          return true;
      }
  }
explain: |
  В очереди — времена разрешённых вызовов внутри окна. Перед проверкой устаревшие снимаются с начала: время растёт, поэтому они всегда там. `<=` выбрасывает вызов ровно `window` назад. Запрещённый вызов не добавляется, иначе постоянные попытки держали бы лимит исчерпанным. Время берётся из `now`, поэтому тест двигает его без ожидания.
variants:
  - prompt: |
      Допишите класс `SessionStore`: он хранит сессии пользователей со сроком жизни `ttl`. `Touch(user)` создаёт сессию или продлевает её (срок отсчитывается от текущего момента). `IsActive(user)` — есть ли сессия, у которой с последнего `Touch` прошло **меньше** `ttl`. `ActiveCount()` — число активных сессий; заодно удаляет истёкшие. Время — из переданной функции `now`.
    starter: |
      public class SessionStore
      {
          public SessionStore(TimeSpan ttl, Func<DateTime> now)
          {
          }

          public void Touch(string user)
          {
          }

          public bool IsActive(string user)
          {
          }

          public int ActiveCount()
          {
          }
      }
    tests: |
      var t = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
      var store = new SessionStore(TimeSpan.FromMinutes(30), () => t);
      store.Touch("ann");
      t = t.AddMinutes(20);
      store.Touch("bob");
      Assert.True(store.IsActive("ann"));
      Assert.Equal(2, store.ActiveCount());
      t = t.AddMinutes(10);
      Assert.False(store.IsActive("ann"));
      Assert.True(store.IsActive("bob"));
      Assert.Equal(1, store.ActiveCount());
      store.Touch("bob");
      t = t.AddMinutes(29);
      Assert.True(store.IsActive("bob"));
      Assert.False(store.IsActive("nobody"));
      store.Touch("ann");
      Assert.Equal(2, store.ActiveCount());
    solution: |
      public class SessionStore
      {
          private readonly TimeSpan _ttl;
          private readonly Func<DateTime> _now;
          private readonly Dictionary<string, DateTime> _lastSeen = new();

          public SessionStore(TimeSpan ttl, Func<DateTime> now)
          {
              _ttl = ttl;
              _now = now;
          }

          public void Touch(string user) => _lastSeen[user] = _now();

          public bool IsActive(string user) =>
              _lastSeen.TryGetValue(user, out var seen) && _now() - seen < _ttl;

          public int ActiveCount()
          {
              var t = _now();
              foreach (var user in _lastSeen.Where(p => t - p.Value >= _ttl).Select(p => p.Key).ToList())
                  _lastSeen.Remove(user);
              return _lastSeen.Count;
          }
      }
    explain: |
      Словарь хранит время последнего обращения. Активность — строгое `< ttl`, поэтому ровно через 30 минут сессия уже истекла. Истёкшие ключи сначала собираются в список и только потом удаляются: менять словарь во время перебора нельзя.
```

::::

::::traps

- **Сначала API**: что при отсутствии ключа, переполнении, неверных аргументах.
- **Внутренняя коллекция наружу** ломает инвариант мимо методов.
- **LRU**: словарь хранит узлы списка, а узел — ключ (для вытеснения).
- **Обновление в LRU** тоже обращение — переносит ключ в начало.
- **Транзакции**: запоминать значение до **первого** изменения и отметку «ключа не было».
- **`DateTime.Now` внутри логики** — не тестируется; внедрите источник времени, используйте UTC.
- **Граница окна** (`<` или `<=`) — решить и проверить тестом.
- **Несколько коллекций под разными блокировками** — не потокобезопасно.

::::

::::summary

```quiz
id: classes-recall
type: recall
prompt: Как решать задачи «напишите класс»?
answer: |
  **Проектирование:** сначала API — методы, поведение при отсутствии (`TryGet`), неверных аргументах, переполнении; инварианты защищает класс (проверки, `private`, наружу — только чтение); сложность каждой операции; минимум, но законченный.
  **Структуры:** LRU = `Dictionary<key, LinkedListNode>` + `LinkedList` (свежие в начале, ключ в узле); транзакции — стек журналов старых значений (`null` — не было), `Rollback` возвращает, `Commit` сливает во внешний через `TryAdd`; окно по времени — очередь времён, снимать устаревшие с начала.
  **Время:** внедрять `Func<DateTime>`/`TimeProvider`, UTC, явная граница окна.
  **Middle:** операция над несколькими коллекциями — одна блокировка; в распределённой системе — внешнее хранилище (Redis).
```

::::

::::test

```quiz
id: test-tryget
type: choice
part: "Проектирование класса"
prompt: "Почему в BCL у Dictionary есть TryGetValue, хотя есть индексатор?"
options:
  - "Индексатор бросает KeyNotFoundException; TryGetValue проверяет и читает за один поиск без исключения"
  - "Индексатор медленнее в 10 раз"
  - "TryGetValue добавляет ключ"
  - "Индексатор нельзя использовать для чтения"
answer: 0
explain: |
  `ContainsKey` + индексатор — два поиска; `TryGetValue` — один.
```

```quiz
id: test-invariant
type: choice
part: "Проектирование класса"
prompt: "Что такое инвариант класса?"
options:
  - "Условие, верное для объекта между любыми вызовами его методов"
  - "Неизменяемое поле"
  - "Интерфейс класса"
  - "Конструктор без параметров"
answer: 0
explain: |
  Например, «размер не больше ёмкости». Его обеспечивают проверки и закрытое состояние.
```

```quiz
id: test-ctor-check
type: choice
part: "Проектирование класса"
prompt: "Где проверять, что ёмкость кэша положительная?"
options:
  - "В конструкторе: объект с неверной ёмкостью не должен существовать"
  - "В каждом методе Get"
  - "Нигде"
  - "В вызывающем коде"
answer: 0
explain: |
  Проверка в конструкторе гарантирует, что дальше все методы работают с корректным состоянием.
```

```quiz
id: test-readonly-out
type: choice
part: "Проектирование класса"
prompt: "Как отдать наружу элементы внутреннего List<T>, не позволяя менять его?"
options:
  - "Свойство типа IReadOnlyList<T> (например, через AsReadOnly()) или копия"
  - "public List<T> Items { get; }"
  - "Сделать поле public readonly"
  - "Отдать через ref"
answer: 0
explain: |
  `readonly` запрещает заменить ссылку, но не менять сам список.
```

```quiz
id: test-lru-evict
type: input
part: "Комбинация структур"
prompt: "Кэш LRU ёмкостью 3: Put(a), Put(b), Put(c), Get(a), Get(b), Put(d). Какой ключ вытеснен?"
answer: "c"
explain: |
  После обращений порядок от свежего: b, a, c. Давний — `c`.
```

```quiz
id: test-lru-cost
type: choice
part: "Комбинация структур"
prompt: "Какая сложность Get в кэше LRU на Dictionary + LinkedList?"
options:
  - "O(1): поиск узла в словаре и перестановка узла в списке"
  - "O(n): перестановка требует поиска по списку"
  - "O(log n)"
  - "O(n log n)"
answer: 0
explain: |
  Перестановка по уже известному узлу не требует поиска.
```

```quiz
id: test-tx-missing
type: choice
part: "Комбинация структур"
prompt: "В транзакции создан новый ключ y. Что должна запомнить транзакция, чтобы Rollback отработал правильно?"
options:
  - "Что ключа не было (например, null), чтобы при откате удалить его"
  - "Значение 0"
  - "Ничего"
  - "Новое значение y"
answer: 0
explain: |
  Иначе откат оставит ключ со значением 0 вместо удаления.
```

```quiz
id: test-window-queue
type: choice
part: "Комбинация структур"
prompt: "Почему в ограничителе запросов устаревшие записи достаточно снимать только с начала очереди?"
options:
  - "Времена добавляются по возрастанию, поэтому самые старые всегда в начале"
  - "Очередь сама удаляет старые элементы"
  - "Потому что очередь отсортирована по ключу"
  - "Так быстрее, но неверно"
answer: 0
explain: |
  Это свойство даёт амортизированное O(1) на вызов.
```

```quiz
id: test-clock-func
type: choice
part: "Время и тестируемость"
prompt: "Какой стандартный тип в .NET 8+ абстрагирует текущее время для тестов?"
options:
  - "TimeProvider"
  - "Stopwatch"
  - "TimeSpan"
  - "DateTimeKind"
answer: 0
explain: |
  В тестах используют `FakeTimeProvider` и двигают время вручную.
```

```quiz
id: test-boundary
type: choice
part: "Время и тестируемость"
prompt: "Окно ограничителя 10 секунд, условие выбрасывания hit <= now - window. Запрос был в 0, сейчас 10. Считается ли он в окне?"
options:
  - "Нет: 0 <= 10 - 10, запрос выброшен"
  - "Да"
  - "Зависит от часового пояса"
  - "Будет исключение"
answer: 0
explain: |
  Граница окна — договорённость; главное — сказать её вслух и проверить тестом.
```

```quiz
id: test-now-test
type: choice
part: "Время и тестируемость"
prompt: "Чем плох класс, который внутри вызывает DateTime.UtcNow?"
options:
  - "Его поведение зависит от реального времени, и тест на «через час» вынужден ждать или не проверяет это вовсе"
  - "UtcNow возвращает неверное время"
  - "Он не компилируется"
  - "Ничем"
answer: 0
explain: |
  Скрытая зависимость от часов — то же, что скрытая зависимость от базы или сети.
```

```quiz
id: test-dst
type: choice
part: "Время и тестируемость"
prompt: "Сессия живёт 30 минут, срок считается через DateTime.Now. Что может пойти не так ночью перехода на зимнее время?"
options:
  - "Часы отходят назад на час, и сессии живут дольше положенного (или интервалы считаются неверно)"
  - "Ничего"
  - "Программа упадёт"
  - "Все сессии удалятся"
answer: 0
explain: |
  UTC не переводят, поэтому интервалы по нему не прыгают.
```

```quiz
id: test-lock-scope
type: choice
part: "Время и тестируемость"
level: middle
prompt: "Ограничитель запросов вызывают из многих потоков. Какой самый простой корректный вариант?"
options:
  - "Одна lock вокруг всего TryAcquire: очистка, проверка и добавление выполняются атомарно"
  - "ConcurrentQueue вместо Queue без блокировки"
  - "lock только вокруг Enqueue"
  - "volatile для очереди"
answer: 0
explain: |
  Между проверкой `Count` и `Enqueue` другой поток может успеть добавить запрос, и лимит будет превышен.
```

```quiz
id: test-distributed-limit
type: choice
part: "Время и тестируемость"
level: middle
prompt: "Сервис запущен на пяти серверах, лимит — 100 запросов в минуту на пользователя для всех серверов вместе. Где хранить счётчики?"
options:
  - "Во внешнем общем хранилище, например Redis с атомарными операциями"
  - "В памяти каждого сервера"
  - "В статическом поле"
  - "В cookie пользователя"
answer: 0
explain: |
  Память одного процесса не видит запросы, пришедшие на другие серверы.
```

::::
