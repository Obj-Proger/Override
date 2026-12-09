---
id: csharp.async.races
title: Гонки, lock и Interlocked
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 7
requires: [csharp.async.async-streams]
quickCheck: [race-why, lock-counter, check-then-act, interlocked-pick]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-race
type: choice
prompt: "Два потока по 100 000 раз выполняют `count++` для общей переменной без всякой защиты. Что будет в count в конце?"
options:
  - "Скорее всего меньше 200 000, и каждый запуск — разное число"
  - "Ровно 200 000"
  - "Ровно 100 000"
  - "Программа не скомпилируется"
answer: 0
explain: |
  `count++` — это три шага: прочитать, прибавить, записать. Потоки перебивают друг друга между шагами, и часть увеличений теряется. Это гонка.
```

::::

::::part Состояние гонки

### Одна операция — три шага

Строка `count++` выглядит как одно действие. Но процессор выполняет её в три шага:

1. **прочитать** значение `count` из памяти;
2. **прибавить** единицу;
3. **записать** результат обратно.

Пока поток один, это неважно. Но если два потока делают `count++` одновременно, их шаги могут перемешаться:

| Шаг | Поток A | Поток B | count в памяти |
|---|---|---|---|
| 1 | читает 5 | | 5 |
| 2 | | читает 5 | 5 |
| 3 | прибавляет: 6 | | 5 |
| 4 | | прибавляет: 6 | 5 |
| 5 | записывает 6 | | 6 |
| 6 | | записывает 6 | 6 |

Оба потока увеличили счётчик, а он вырос на один. Одно увеличение **потерялось**.

Это **состояние гонки** (race condition): результат зависит от того, в каком порядке потоки выполнили свои шаги. А этот порядок решает планировщик, и каждый раз он разный.

Аналогия: два человека одновременно смотрят в общую таблицу с остатком товара, видят «5», каждый продаёт по одной штуке и пишет «4». Продано две, а в таблице четыре.

### Почему гонки коварны

- **Не воспроизводятся.** На вашей машине тест проходит 100 раз подряд, а на сервере под нагрузкой раз в день теряются деньги.
- **Прячутся при отладке.** Точка останова меняет порядок потоков, и ошибка исчезает.
- **Не видны в коде.** `count++` выглядит безобидно.

### Когда гонки нет

Гонка возможна, только если одновременно выполняется всё сразу:

1. данные **общие** для нескольких потоков;
2. хотя бы один поток их **меняет**;
3. доступ **ничем не защищён**.

Уберите любое условие — и гонки нет. Поэтому есть три стратегии:

- **не делить данные:** у каждого потока свои локальные переменные, результаты собираются в конце;
- **не менять данные:** неизменяемые объекты (`record`, `readonly`, `ImmutableList`) можно читать из скольких угодно потоков;
- **защищать доступ:** `lock`, `Interlocked`, потокобезопасные коллекции.

```quiz
id: race-why
type: choice
prompt: Почему count++ из двух потоков без защиты теряет увеличения?
options:
  - "Это чтение, сложение и запись; потоки могут прочитать одно и то же значение и записать одинаковый результат"
  - "Процессор не умеет прибавлять единицу из двух потоков"
  - "Сборщик мусора сбрасывает переменную"
  - "count++ выполняется только в главном потоке"
answer: 0
explain: |
  Между чтением и записью другой поток успевает прочитать старое значение. Оба записывают «старое + 1», и одно увеличение пропадает.
variants:
  - prompt: При каком условии гонка за общими данными невозможна?
    options:
      - "Если все потоки только читают данные и никто их не меняет"
      - "Если потоков ровно два"
      - "Если код запускается в Release"
      - "Если переменная объявлена как int"
    answer: 0
    explain: |
      Гонке нужна запись. Неизменяемые данные можно безопасно читать из любого числа потоков.
```

```quiz
id: race-strategies
type: multi
prompt: Какие способы убирают гонку за общим счётчиком?
options:
  - "Каждому потоку считать в своей локальной переменной и сложить результаты в конце"
  - "Защитить увеличение через lock"
  - "Использовать Interlocked.Increment"
  - "Добавить Thread.Sleep(10) перед увеличением"
answer: [0, 1, 2]
explain: |
  Локальные счётчики не делят данные, `lock` и `Interlocked` защищают доступ. `Sleep` только меняет вероятность совпадения шагов, гонка остаётся.
```

::::

::::part lock

### Один в комнате

Самый универсальный способ защиты — **взаимное исключение**: в защищённый участок кода может войти только **один** поток за раз. Остальные ждут у входа.

В C# для этого есть инструкция **`lock`**:

```csharp
private readonly object _sync = new();
private int _count;

public void Increment()
{
    lock (_sync)
    {
        _count++;  // только один поток одновременно
    }
}
```

Разберём:

1. `_sync` — объект-**замок**. Подойдёт любой объект ссылочного типа, но принято заводить отдельное закрытое поле только для этого.
2. Поток, дошедший до `lock (_sync)`, пытается взять замок. Если он свободен — берёт и входит.
3. Если замок занят другим потоком, этот поток **ждёт**, пока тот не выйдет.
4. При выходе из блока — обычном, через `return` или исключение — замок освобождается автоматически.

Участок кода внутри `lock` называют **критической секцией**.

Аналогия: ключ от единственной примерочной. Кто взял ключ, тот примеряет. Остальные стоят в очереди. Вернул ключ — заходит следующий.

С .NET 9 есть специальный тип `System.Threading.Lock`: `private readonly Lock _sync = new();` и тот же `lock (_sync)`. Он чуть быстрее и честнее показывает намерение.

### Все обращения под одним замком

Замок защищает данные, только если **все** обращения к ним — и запись, и чтение — идут под **одним и тем же** замком.

```csharp
public int Count
{
    get { lock (_sync) return _count; }  // чтение тоже под замком
}
```

Если один метод меняет `_count` под `_sync`, а другой — без замка или под другим объектом, защиты нет.

### Проверить и действовать — вместе

Частая гонка выглядит так:

```csharp
if (_balance >= amount)  // (1) проверили
    _balance -= amount;  // (2) действуем
```

Каждая строка по отдельности может быть даже защищена, но между (1) и (2) другой поток успеет снять деньги. Оба увидят «денег хватает» и уведут баланс в минус. Это гонка **«проверить, затем действовать»** (check-then-act). Проверка и действие должны быть в **одной** критической секции:

```csharp
lock (_sync)
{
    if (_balance < amount)
        return false;
    _balance -= amount;
    return true;
}
```

То же самое со словарями: «если ключа нет — добавить» должно быть одним защищённым действием.

### На чём не делать lock

- **`lock (this)`** — замком может воспользоваться любой внешний код, у которого есть ссылка на объект, и случайно заблокировать вас.
- **`lock (typeof(MyClass))`** и **`lock ("строка")`** — то же самое: эти объекты общие для всей программы.
- **Значимый тип** (`lock (_count)`) — не компилируется: значение упаковывалось бы в новый объект каждый раз.

Правило: замок — **закрытое поле `readonly`**, созданное только для блокировки.

### Цена lock

Пока поток ждёт замок, он **заблокирован**. Поэтому внутри `lock`:

- делают **как можно меньше** — только работу с общими данными;
- **не вызывают** долгие операции, сеть и базу;
- **не пишут `await`** — компилятор это запрещает.

### Взаимная блокировка через lock

Если поток A взял замок X и ждёт Y, а поток B взял Y и ждёт X — оба ждут вечно. Защита: всегда брать несколько замков **в одном и том же порядке** во всём коде, а лучше — не держать два замка одновременно.

```quiz
id: lock-counter
type: output
prompt: Что выведет код?
code: |
  var sync = new object();
  int count = 0;
  var threads = new List<Thread>();
  for (int t = 0; t < 4; t++)
  {
      var th = new Thread(() =>
      {
          for (int i = 0; i < 50_000; i++)
              lock (sync)
                  count++;
      });
      threads.Add(th);
      th.Start();
  }
  foreach (var th in threads)
      th.Join();
  Console.WriteLine(count);
answer: "200000"
explain: |
  Каждое увеличение выполняется под одним замком, поэтому шаги потоков не перемешиваются. 4 потока по 50 000 увеличений — ровно 200 000 при каждом запуске.
variants:
  - code: |
      var sync = new object();
      var list = new List<int>();
      var threads = new List<Thread>();
      for (int t = 0; t < 3; t++)
      {
          var th = new Thread(() =>
          {
              for (int i = 0; i < 1000; i++)
                  lock (sync)
                      list.Add(i);
          });
          threads.Add(th);
          th.Start();
      }
      foreach (var th in threads)
          th.Join();
      Console.WriteLine(list.Count);
    answer: "3000"
    explain: |
      `List<T>` не потокобезопасен, но под замком в него добавляет только один поток за раз. Ничего не теряется: 3 × 1000.
```

```quiz
id: check-then-act
type: find-bug
prompt: Метод вызывают из многих потоков, и баланс иногда уходит в минус. В какой строке нужно исправить?
code: |
  public bool Withdraw(decimal amount)
  {
      if (_balance < amount)
          return false;
      lock (_sync)
      {
          _balance -= amount;
      }
      return true;
  }
answer: [3, 5]
explain: |
  Проверка в строке 3 стоит вне замка. Два потока могут оба пройти проверку, а потом по очереди списать деньги. `lock` из строки 5 должен охватывать и проверку, и списание.
```

```quiz
id: lock-this
type: choice
prompt: Почему не рекомендуют писать lock (this)?
options:
  - "Внешний код тоже может заблокировать этот объект и помешать или вызвать взаимную блокировку"
  - "lock (this) не компилируется"
  - "this нельзя использовать в многопоточном коде"
  - "lock (this) блокирует все объекты класса сразу"
answer: 0
explain: |
  Ссылка на объект доступна снаружи, и чужой код может сделать `lock` на нём. Закрытое поле-замок видно только вашему классу.
```

::::

::::part Interlocked и volatile

### Атомарные операции

Для простых операций над одним числом `lock` — слишком тяжёлое оружие. Есть класс **`Interlocked`**: его методы выполняются **атомарно** — как одно неделимое действие, которое другой поток не может прервать посередине. Процессор поддерживает такие операции напрямую.

```csharp
Interlocked.Increment(ref _count);              // _count++, атомарно
Interlocked.Decrement(ref _count);              // _count--
Interlocked.Add(ref _total, 10);                // _total += 10
int old = Interlocked.Exchange(ref _state, 1);  // записать 1, вернуть старое
```

`ref` нужен, потому что метод должен изменить саму переменную, а не её копию.

### CompareExchange

Самая мощная операция — `Interlocked.CompareExchange(ref x, newValue, expected)`: «если `x` сейчас равен `expected`, запиши `newValue`». Возвращает значение, которое было до попытки. С её помощью делают, например, «выполнить один раз»:

```csharp
private int _started;  // 0 — ещё нет, 1 — уже

public void StartOnce()
{
    if (Interlocked.CompareExchange(ref _started, 1, 0) == 0)
        Console.WriteLine("Запускаю");  // только первый поток попадёт сюда
}
```

### Когда что

- **`Interlocked`** — одна переменная, простая операция: счётчик запросов, флаг, идентификатор.
- **`lock`** — несколько связанных переменных или несколько шагов, которые должны выглядеть как одно действие: «проверить баланс и списать», «обновить сумму и количество».

### Видимость изменений

Есть ещё одна неочевидная проблема. Компилятор и процессор ради скорости могут **кэшировать** значение переменной и **переставлять** операции. Поток может не увидеть изменение, сделанное другим потоком:

```csharp
private bool _stop;

void Worker()
{
    while (!_stop) { }  // в Release может крутиться вечно: _stop прочитан один раз
}
```

`lock` и `Interlocked` решают и это: они создают **барьер памяти**, после которого поток видит актуальные значения. Для простого флага можно пометить поле `volatile`: каждое чтение пойдёт в память. Но `volatile` **не делает `count++` атомарным** — это только про видимость. На практике вместо самодельных флагов используют `CancellationToken`.

```quiz
id: interlocked-pick
type: choice
prompt: Нужно считать число обработанных запросов из многих потоков. Что проще и быстрее всего?
options:
  - "Interlocked.Increment(ref _processed)"
  - "volatile int _processed и _processed++"
  - "lock (this) { _processed++; }"
  - "Обычный _processed++ — на int гонок не бывает"
answer: 0
explain: |
  `Interlocked.Increment` атомарно увеличивает одну переменную без замка. `volatile` не делает `++` атомарным, `lock (this)` плох из-за открытого замка, а обычный `++` теряет увеличения.
variants:
  - prompt: Когда Interlocked не подходит и нужен lock?
    options:
      - "Когда нужно согласованно изменить несколько связанных переменных"
      - "Когда нужно увеличить один счётчик"
      - "Когда нужно атомарно заменить ссылку"
      - "Когда нужно атомарно прибавить число"
    answer: 0
    explain: |
      `Interlocked` работает с одной переменной за раз. Несколько изменений, которые должны выглядеть одним действием, защищают замком.
```

```quiz
id: interlocked-output
type: output
prompt: Что выведет код?
code: |
  int count = 0;
  var threads = Enumerable.Range(0, 4)
      .Select(_ => new Thread(() =>
      {
          for (int i = 0; i < 25_000; i++)
              Interlocked.Increment(ref count);
      }))
      .ToList();
  threads.ForEach(t => t.Start());
  threads.ForEach(t => t.Join());
  Console.WriteLine(count);
answer: "100000"
explain: |
  `Interlocked.Increment` — атомарное увеличение, ни одно не теряется. 4 × 25 000 = 100 000.
```

```quiz
id: compare-exchange
type: output
prompt: Что выведет код?
code: |
  int state = 0;
  int a = Interlocked.CompareExchange(ref state, 5, 0);
  int b = Interlocked.CompareExchange(ref state, 9, 0);
  Console.WriteLine($"{a} {b} {state}");
answer: "0 5 5"
explain: |
  Первый вызов видит 0 (как ожидалось) и записывает 5, возвращая старое значение 0. Второй ожидает 0, но там уже 5 — ничего не меняет и возвращает 5.
```

:::level middle

### Модель памяти

C# гарантирует, что внутри одного потока код выглядит выполненным по порядку. Между потоками порядок записей и чтений без синхронизации **не гарантирован**. Барьеры памяти ставят: `lock` (вход и выход), `Interlocked`, `volatile`-чтение/запись, `Volatile.Read`/`Volatile.Write`, завершение задачи и `await`.

### Блокировка с двойной проверкой

Классический ленивый синглтон:

```csharp
if (_instance is null)
{
    lock (_sync)
    {
        _instance ??= new Service();
    }
}
return _instance;
```

Вторая проверка внутри замка нужна, потому что два потока могут пройти первую одновременно. Писать такое руками не нужно: есть `Lazy<T>`, который делает это правильно (по умолчанию в режиме `ExecutionAndPublication`).

### ReaderWriterLockSlim

Если данные читают часто, а меняют редко, `ReaderWriterLockSlim` разрешает **много читателей одновременно** и одного писателя. Но он сложнее и медленнее `lock` на коротких участках — берут его только по замерам.

```quiz
id: lazy-t
type: choice
level: middle
prompt: Как проще всего сделать потокобезопасную ленивую инициализацию тяжёлого объекта?
options:
  - "Lazy<T>: объект создастся один раз при первом обращении к Value"
  - "Проверка if (_x == null) _x = new X(); без замка"
  - "volatile поле и Thread.Sleep"
  - "Создать объект в каждом потоке заново"
answer: 0
explain: |
  `Lazy<T>` в режиме по умолчанию гарантирует, что фабрика выполнится один раз, даже если первым к `Value` придут несколько потоков.
```

:::

::::

::::practice

```quiz
id: account-task
type: code
lang: csharp
prompt: |
  Допишите потокобезопасный класс `Account`. `Deposit` добавляет сумму. `TryWithdraw` списывает сумму и возвращает `true`, если денег хватает, иначе ничего не меняет и возвращает `false`. `Balance` возвращает текущий баланс. Все обращения к балансу должны идти под одним замком, а проверка и списание — в одной критической секции.
starter: |
  public class Account
  {
      private readonly object _sync = new();
      private decimal _balance;

      public decimal Balance
      {
          get
          {
          }
      }

      public void Deposit(decimal amount)
      {
      }

      public bool TryWithdraw(decimal amount)
      {
      }
  }
tests: |
  var a = new Account();
  a.Deposit(100);
  Assert.True(a.TryWithdraw(70));
  Assert.False(a.TryWithdraw(50));
  Assert.Equal(30m, a.Balance);
  var b = new Account();
  b.Deposit(1000);
  var tasks = Enumerable.Range(0, 20).Select(_ => Task.Run(() =>
  {
      int ok = 0;
      for (int i = 0; i < 100; i++)
          if (b.TryWithdraw(1)) ok++;
      return ok;
  })).ToList();
  int total = (await Task.WhenAll(tasks)).Sum();
  Assert.Equal(1000, total);
  Assert.Equal(0m, b.Balance);
solution: |
  public class Account
  {
      private readonly object _sync = new();
      private decimal _balance;

      public decimal Balance
      {
          get
          {
              lock (_sync)
                  return _balance;
          }
      }

      public void Deposit(decimal amount)
      {
          lock (_sync)
              _balance += amount;
      }

      public bool TryWithdraw(decimal amount)
      {
          lock (_sync)
          {
              if (_balance < amount)
                  return false;
              _balance -= amount;
              return true;
          }
      }
  }
explain: |
  `decimal` — 16 байт, его чтение и запись даже не атомарны, поэтому под замком и чтение. Проверка и списание внутри одного `lock` не дают двум потокам одновременно увидеть «денег хватает». Ровно 1000 успешных списаний по 1 — баланс 0, не меньше.
variants:
  - prompt: |
      Допишите потокобезопасный класс `Tickets`. В конструктор передаётся число мест. `TryBook(name)` бронирует место для имени: если места есть и это имя ещё не бронировало — добавляет имя и возвращает `true`, иначе `false`. `Booked` возвращает копию списка имён. Используйте один замок.
    starter: |
      public class Tickets(int seats)
      {
          private readonly object _sync = new();
          private readonly List<string> _names = new();

          public bool TryBook(string name)
          {
          }

          public List<string> Booked
          {
              get
              {
              }
          }
      }
    tests: |
      var t = new Tickets(2);
      Assert.True(t.TryBook("Аня"));
      Assert.False(t.TryBook("Аня"));
      Assert.True(t.TryBook("Борис"));
      Assert.False(t.TryBook("Вера"));
      Assert.Equal(new List<string> { "Аня", "Борис" }, t.Booked);
      var big = new Tickets(50);
      var tasks = Enumerable.Range(0, 100).Select(i => Task.Run(() => big.TryBook("u" + i))).ToList();
      int ok = (await Task.WhenAll(tasks)).Count(x => x);
      Assert.Equal(50, ok);
      Assert.Equal(50, big.Booked.Count);
    solution: |
      public class Tickets(int seats)
      {
          private readonly object _sync = new();
          private readonly List<string> _names = new();

          public bool TryBook(string name)
          {
              lock (_sync)
              {
                  if (_names.Count >= seats || _names.Contains(name))
                      return false;
                  _names.Add(name);
                  return true;
              }
          }

          public List<string> Booked
          {
              get
              {
                  lock (_sync)
                      return new List<string>(_names);
              }
          }
      }
    explain: |
      Проверка «есть ли места и не бронировал ли уже» и добавление — одна критическая секция. `Booked` возвращает копию: отдать сам список наружу значило бы разрешить менять его без замка.
```

```quiz
id: once-task
type: code
lang: csharp
prompt: |
  Допишите класс `OnceRunner`. Метод `TryRun(action)` выполняет `action`, только если до этого ни один вызов `TryRun` не выполнил своё действие, и возвращает `true`. Все последующие вызовы ничего не делают и возвращают `false`. Используйте `Interlocked.CompareExchange`, без `lock`.
starter: |
  public class OnceRunner
  {
      private int _done;

      public bool TryRun(Action action)
      {
      }
  }
tests: |
  var r = new OnceRunner();
  int runs = 0;
  Assert.True(r.TryRun(() => runs++));
  Assert.False(r.TryRun(() => runs++));
  Assert.Equal(1, runs);
  var r2 = new OnceRunner();
  int count = 0;
  var tasks = Enumerable.Range(0, 50).Select(_ => Task.Run(() => r2.TryRun(() => Interlocked.Increment(ref count)))).ToList();
  int winners = (await Task.WhenAll(tasks)).Count(x => x);
  Assert.Equal(1, winners);
  Assert.Equal(1, count);
solution: |
  public class OnceRunner
  {
      private int _done;

      public bool TryRun(Action action)
      {
          if (Interlocked.CompareExchange(ref _done, 1, 0) != 0)
              return false;

          action();
          return true;
      }
  }
explain: |
  `CompareExchange` атомарно меняет 0 на 1 и возвращает старое значение. Только один поток увидит 0 — он и выполнит действие. Остальные увидят 1 и сразу выйдут.
```

::::

::::traps

- **`count++` — не атомарная операция.** Из нескольких потоков — `Interlocked.Increment` или `lock`.
- **Защищайте и чтение, и запись одним и тем же замком.**
- **Проверка и действие — в одной критической секции**, иначе гонка check-then-act.
- **Не блокируйте на `this`, `typeof(...)` и строках.** Замок — закрытое `readonly`-поле.
- **Внутри `lock` — минимум работы**, без сети, базы и `await`.
- **`volatile` — про видимость, не про атомарность.**
- **Гонку не лечат `Thread.Sleep`.** Она станет реже, но не исчезнет.

::::

::::summary

```quiz
id: races-recall
type: recall
prompt: Что такое состояние гонки и как от него защищаться в C#?
answer: |
  **Гонка:** результат зависит от порядка шагов потоков. `count++` — чтение, сложение, запись; потоки перемешивают шаги и теряют изменения. Нужно три условия: общие данные, запись, нет защиты. Стратегии: не делить (локальные данные), не менять (неизменяемые объекты), защищать.
  **lock:** взаимное исключение по объекту-замку (закрытое `readonly`-поле, с .NET 9 — тип `Lock`). Все обращения — под одним замком; проверка и действие — в одной секции (check-then-act). Не `this`/`typeof`/строки. Внутри — минимум, без `await` и долгих вызовов. Несколько замков — в одном порядке, иначе взаимная блокировка.
  **Interlocked:** атомарные `Increment`, `Add`, `Exchange`, `CompareExchange` для одной переменной. Для нескольких связанных — `lock`.
  **Видимость:** `lock` и `Interlocked` ставят барьеры памяти; `volatile` — только видимость, не атомарность; для остановки — `CancellationToken`.
  **Middle:** модель памяти, двойная проверка → `Lazy<T>`, `ReaderWriterLockSlim` для частого чтения.
```

::::

::::test

```quiz
id: test-race-def
type: choice
part: "Состояние гонки"
prompt: Что такое состояние гонки?
options:
  - "Ошибка, при которой результат зависит от того, в каком порядке потоки выполнили свои шаги"
  - "Соревнование потоков за процессорное время"
  - "Ситуация, когда поток выполняется слишком быстро"
  - "Исключение при одновременном запуске двух задач"
answer: 0
explain: |
  Порядок шагов потоков не определён, поэтому при гонке программа то работает правильно, то нет.
```

```quiz
id: test-race-conditions
type: multi
part: "Состояние гонки"
prompt: Что нужно, чтобы возникла гонка за данными?
options:
  - "Данные доступны нескольким потокам"
  - "Хотя бы один поток данные меняет"
  - "Доступ ничем не защищён"
  - "Данные хранятся в стеке"
answer: [0, 1, 2]
explain: |
  Все три условия одновременно. Локальные переменные в стеке принадлежат одному потоку и гонки не создают.
```

```quiz
id: test-race-debug
type: choice
part: "Состояние гонки"
prompt: Почему гонки трудно найти отладчиком?
options:
  - "Остановка в отладчике меняет порядок выполнения потоков, и ошибка может исчезнуть"
  - "Отладчик не работает с потоками"
  - "Гонки бывают только в Release"
  - "Отладчик автоматически ставит lock"
answer: 0
explain: |
  Гонка зависит от точного чередования шагов. Любая пауза меняет его, поэтому ошибку часто ловят логами, нагрузочными тестами и чтением кода.
```

```quiz
id: test-lock-output
type: output
part: "lock"
prompt: Что выведет код?
code: |
  var sync = new object();
  long total = 0;
  var threads = Enumerable.Range(1, 3)
      .Select(n => new Thread(() =>
      {
          for (int i = 0; i < 1000; i++)
              lock (sync)
                  total += n;
      }))
      .ToList();
  threads.ForEach(t => t.Start());
  threads.ForEach(t => t.Join());
  Console.WriteLine(total);
answer: "6000"
explain: |
  Потоки прибавляют 1, 2 и 3 по тысяче раз под одним замком: 1000 + 2000 + 3000 = 6000.
```

```quiz
id: test-different-locks
type: find-bug
part: "lock"
prompt: Счётчик всё равно теряет увеличения. В какой строке ошибка?
code: |
  public class Counter
  {
      private int _value;

      public void Increment()
      {
          lock (new object())
          {
              _value++;
          }
      }
  }
answer: 7
explain: |
  Каждый вызов создаёт новый объект-замок, поэтому потоки никогда не ждут друг друга. Замок должен быть общим: закрытое поле `private readonly object _sync = new();`.
```

```quiz
id: test-lock-await
type: choice
part: "lock"
prompt: Почему внутри lock нельзя делать запрос к базе данных?
options:
  - "Все остальные потоки будут ждать замок, пока идёт долгий запрос; а await внутри lock не компилируется"
  - "Запросы к базе запрещены в многопоточных программах"
  - "lock сбрасывает соединение с базой"
  - "База данных сама использует lock"
answer: 0
explain: |
  Критическая секция должна быть короткой: каждый ждущий поток заблокирован. Асинхронный запрос через `await` внутри `lock` запрещён компилятором.
```

```quiz
id: test-deadlock-order
type: choice
part: "lock"
prompt: Поток A берёт замок X, потом Y. Поток B берёт Y, потом X. Иногда программа зависает. Как исправить?
options:
  - "Брать замки во всех местах в одном порядке: сначала X, потом Y"
  - "Добавить Thread.Sleep между взятием замков"
  - "Заменить lock на volatile"
  - "Использовать больше потоков"
answer: 0
explain: |
  Это взаимная блокировка: каждый держит один замок и ждёт другой. Единый порядок взятия исключает круговое ожидание.
```

```quiz
id: test-check-act-dict
type: choice
part: "lock"
prompt: "Код `if (!_cache.ContainsKey(k)) _cache[k] = Load(k);` вызывают из многих потоков с обычным Dictionary. В чём проблема?"
options:
  - "Это check-then-act: два потока могут оба не найти ключ, а сам Dictionary не потокобезопасен"
  - "Dictionary запрещено использовать для кэша"
  - "ContainsKey работает медленно"
  - "Проблемы нет, Dictionary потокобезопасен"
answer: 0
explain: |
  Между проверкой и записью другой поток успевает сделать то же самое. А одновременная запись в `Dictionary` может даже повредить его внутреннюю структуру.
```

```quiz
id: test-interlocked-add
type: output
part: "Interlocked и volatile"
prompt: Что выведет код?
code: |
  int x = 10;
  int r1 = Interlocked.Add(ref x, 5);
  int r2 = Interlocked.Exchange(ref x, 100);
  Console.WriteLine($"{r1} {r2} {x}");
answer: "15 15 100"
explain: |
  `Add` возвращает новое значение (15). `Exchange` записывает 100 и возвращает старое значение (15).
```

```quiz
id: test-volatile
type: choice
part: "Interlocked и volatile"
prompt: "Делает ли `volatile int count` операцию `count++` безопасной для нескольких потоков?"
options:
  - "Нет: volatile гарантирует свежее чтение, но ++ остаётся тремя шагами"
  - "Да, volatile делает любые операции атомарными"
  - "Да, но только для int"
  - "volatile нельзя применить к int"
answer: 0
explain: |
  `volatile` влияет только на видимость изменений между потоками. Для атомарного увеличения нужен `Interlocked.Increment` или `lock`.
```

```quiz
id: test-when-lock
type: choice
part: "Interlocked и volatile"
prompt: "Нужно одновременно увеличить `_sum` на сумму заказа и `_count` на 1, чтобы среднее всегда было правильным. Что выбрать?"
options:
  - "lock вокруг обоих изменений"
  - "Два вызова Interlocked подряд"
  - "volatile на оба поля"
  - "Ничего, это безопасно"
answer: 0
explain: |
  Два отдельных атомарных изменения не атомарны вместе: другой поток может прочитать новую сумму и старое количество. Связанные изменения защищают одним замком.
```

```quiz
id: test-lazy
type: choice
part: "Interlocked и volatile"
level: middle
prompt: Зачем в блокировке с двойной проверкой вторая проверка внутри lock?
options:
  - "Два потока могут одновременно пройти первую проверку, и без второй объект создастся дважды"
  - "Чтобы ускорить чтение"
  - "Первая проверка нужна только для отладки"
  - "Без второй проверки lock не компилируется"
answer: 0
explain: |
  Первая проверка экономит замок, когда объект уже создан. Вторая гарантирует, что внутри замка объект создаст только первый поток. Готовое решение — `Lazy<T>`.
```

```quiz
id: test-rwlock
type: choice
part: "Interlocked и volatile"
level: middle
prompt: Когда может пригодиться ReaderWriterLockSlim вместо lock?
options:
  - "Данные очень часто читают и редко меняют, и замеры показали, что lock мешает"
  - "Всегда, он быстрее lock"
  - "Когда внутри нужен await"
  - "Когда данные меняют чаще, чем читают"
answer: 0
explain: |
  Он позволяет нескольким читателям работать одновременно. Но он сложнее и на коротких участках медленнее обычного `lock`, поэтому его выбирают по замерам. `await` внутри не поддерживает и он.
```

::::
