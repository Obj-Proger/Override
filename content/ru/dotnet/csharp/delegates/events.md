---
id: csharp.delegates.events
title: События
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 3
requires: [csharp.delegates.lambdas]
quickCheck: [event-outside, no-subscribers, lambda-unsubscribe, handler-exception]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-event
type: output
prompt: Что выведет код?
code: |
  var button = new Button();
  button.Clicked += () => Console.Write("A");
  button.Clicked += () => Console.Write("B");
  button.Click();
  button.Click();

  public class Button
  {
      public event Action? Clicked;

      public void Click() => Clicked?.Invoke();
  }
answer: "ABAB"
explain: |
  Событие хранит список обработчиков, как многоадресный делегат. Каждый `Click()` вызывает их все в порядке подписки.
variants:
  - code: |
      var button = new Button();
      button.Click();
      button.Clicked += () => Console.Write("A");
      button.Click();
      button.Clicked += () => Console.Write("B");
      button.Click();

      public class Button
      {
          public event Action? Clicked;

          public void Click() => Clicked?.Invoke();
      }
    answer: "AAB"
    explain: |
      Первый `Click()` — подписчиков нет, `?.Invoke` ничего не делает. Дальше вызываются те обработчики, которые подписаны к моменту вызова: сначала только `A`, потом `A` и `B`.
```

::::

::::part Событие: кто сообщает и кто слушает

Объект часто должен сообщить другим, что с ним что-то произошло: кнопку нажали, заказ оплачен, файл загружен. При этом он не должен знать, **кто** его слушает. Для этого есть **события**.

- **Издатель** — класс, который объявляет событие и **вызывает** (говорят «возбуждает») его.
- **Подписчики** — те, кто добавил к событию свой **обработчик** — метод или лямбду.

Событие объявляют ключевым словом `event` перед полем-делегатом:

```csharp
public class Order
{
    public event Action<decimal>? Paid;  // событие: обработчики получают сумму

    public void Pay(decimal amount)
    {
        // ... списали деньги
        Paid?.Invoke(amount);  // сообщить всем подписчикам
    }
}

var order = new Order();
order.Paid += amount => Console.WriteLine($"Чек на {amount}");  // подписка
order.Paid += SendEmail;                                        // ещё один обработчик
order.Pay(500);                                                 // вызовутся оба обработчика по порядку подписки
```

Внутри событие — тот же многоадресный делегат. Пока подписчиков нет, в нём `null`, поэтому вызывают через `?.Invoke`.

**Зачем `event`, если есть просто поле-делегат?** Слово `event` ограничивает, что можно делать **снаружи класса**: только подписаться `+=` и отписаться `-=`. Вызвать событие, присвоить ему `=` или прочитать его значение может только сам класс-издатель.

```csharp
public Action<decimal>? PaidField;   // обычное поле-делегат
public event Action<decimal>? Paid;  // событие

order.PaidField = Log;       // можно — и все прежние подписчики стёрты
order.PaidField?.Invoke(0);  // можно — кто угодно «оплатит» заказ
order.Paid = Log;            // ошибка компиляции
order.Paid?.Invoke(0);       // ошибка компиляции
order.Paid += Log;           // можно
```

С обычным полем один подписчик может случайно отписать всех остальных, написав `=` вместо `+=`, или возбудить событие от имени объекта. `event` закрывает обе ошибки.

```quiz
id: event-outside
type: find-bug
prompt: В какой строке ошибка компиляции?
code: |
  var ticker = new Ticker();
  ticker.Tick += () => Console.WriteLine("тик");
  ticker.Tick?.Invoke();
  ticker.Run();

  public class Ticker
  {
      public event Action? Tick;

      public void Run() => Tick?.Invoke();
  }
answer: 3
explain: |
  Снаружи класса у события доступны только `+=` и `-=`. Вызвать событие может только сам издатель — здесь это делает метод `Run`.
variants:
  - code: |
      var ticker = new Ticker();
      ticker.Tick += () => Console.WriteLine("тик");
      ticker.Tick = () => Console.WriteLine("так");
      ticker.Run();

      public class Ticker
      {
          public event Action? Tick;

          public void Run() => Tick?.Invoke();
      }
    explain: |
      Снаружи класса событию нельзя присвоить значение через `=`: это стёрло бы всех подписчиков. Доступны только `+=` и `-=`.
```

```quiz
id: no-subscribers
type: output
prompt: Что выведет код?
code: |
  var sensor = new Sensor();
  sensor.Measure(5);
  sensor.Measured += v => Console.Write($"[{v}]");
  sensor.Measure(7);
  Console.Write("готово");

  public class Sensor
  {
      public event Action<int>? Measured;

      public void Measure(int value) => Measured?.Invoke(value);
  }
answer: "[7]готово"
explain: |
  При первом измерении подписчиков нет, событие равно `null`, и `?.Invoke` ничего не делает. Второе измерение вызывает подписанный обработчик.
variants:
  - code: |
      var sensor = new Sensor();
      sensor.Measured += v => Console.Write($"[{v}]");
      sensor.Measure(5);
      sensor.Measure(7);
      Console.Write("готово");

      public class Sensor
      {
          public event Action<int>? Measured;

          public void Measure(int value) => Measured?.Invoke(value);
      }
    answer: "[5][7]готово"
    explain: |
      Обработчик подписан до обоих измерений, поэтому вызывается дважды — с каждым значением.
```

::::

::::part EventHandler и соглашения

В .NET у событий есть общепринятая форма. Обработчик получает два параметра: **`sender`** — объект, который возбудил событие, и **`e`** — данные события:

```csharp
public delegate void EventHandler(object? sender, EventArgs e);
public delegate void EventHandler<TEventArgs>(object? sender, TEventArgs e);
```

Данные события описывают классом, который по традиции наследует `EventArgs` и называется `...EventArgs`. Если данных нет, передают `EventArgs.Empty`.

```csharp
public class PriceChangedEventArgs : EventArgs
{
    public decimal OldPrice { get; }
    public decimal NewPrice { get; }

    public PriceChangedEventArgs(decimal oldPrice, decimal newPrice)
    {
        OldPrice = oldPrice;
        NewPrice = newPrice;
    }
}

public class Product
{
    private decimal _price;

    public event EventHandler<PriceChangedEventArgs>? PriceChanged;

    public decimal Price
    {
        get => _price;
        set
        {
            if (value == _price) return;  // не изменилась — не сообщаем
            var old = _price;
            _price = value;
            OnPriceChanged(new PriceChangedEventArgs(old, value));
        }
    }

    protected virtual void OnPriceChanged(PriceChangedEventArgs e) =>
        PriceChanged?.Invoke(this, e);  // sender — этот объект
}
```

Соглашения об именах:

- событие называют глаголом или причастием: `Click`, `PriceChanged`, `Closing` (перед действием), `Closed` (после);
- метод, который возбуждает событие, — `On` + имя события: `OnPriceChanged`. Его делают `protected virtual`, чтобы наследник мог возбудить событие или добавить свою логику — сам наследник вызвать событие базового класса напрямую не может;
- обработчик у подписчика часто называют `ИмяОбъекта_ИмяСобытия`: `product_PriceChanged`.

Через `sender` один обработчик может обслуживать несколько издателей и понять, кто именно сообщил:

```csharp
void OnAnyPriceChanged(object? sender, PriceChangedEventArgs e)
{
    var product = (Product)sender!;
    Console.WriteLine($"{product.Price}: было {e.OldPrice}");
}
```

`Action<...>` для событий тоже работает и короче, но в библиотеках и фреймворках .NET почти везде `EventHandler`: так обработчики единообразны, а в `EventArgs` можно добавить новые поля, не ломая подписчиков.

```quiz
id: eventhandler-shape
type: choice
prompt: |
  Событие объявлено как `event EventHandler<OrderEventArgs>? Shipped`. Какой метод можно на него подписать?
options:
  - "void OnShipped(object? sender, OrderEventArgs e)"
  - "void OnShipped(OrderEventArgs e)"
  - "void OnShipped(object? sender)"
  - "bool OnShipped(object? sender, OrderEventArgs e)"
answer: 0
explain: |
  `EventHandler<T>` — делегат с параметрами `object? sender` и `T e`, возвращающий `void`.
```

```quiz
id: changed-only
type: output
prompt: Что выведет код?
code: |
  var p = new Product();
  p.PriceChanged += (sender, e) => Console.Write($"{e.Old}→{e.New} ");
  p.Price = 10;
  p.Price = 10;
  p.Price = 15;

  public class PriceEventArgs(decimal old, decimal @new) : EventArgs
  {
      public decimal Old { get; } = old;
      public decimal New { get; } = @new;
  }

  public class Product
  {
      private decimal _price;
      public event EventHandler<PriceEventArgs>? PriceChanged;

      public decimal Price
      {
          get => _price;
          set
          {
              if (value == _price) return;
              var old = _price;
              _price = value;
              PriceChanged?.Invoke(this, new PriceEventArgs(old, value));
          }
      }
  }
answer: "0→10 10→15"
explain: |
  Второе присваивание `10` ничего не меняет, и сеттер выходит до вызова события. Событие сообщает только о настоящих изменениях.
```

::::

::::part Подписка, отписка и утечки

**Отписка лямбдой не работает.** Две одинаково написанные лямбды — два разных объекта-делегата, поэтому `-=` с новой лямбдой ничего не находит и не убирает:

```csharp
button.Clicked += () => Console.WriteLine("клик");
button.Clicked -= () => Console.WriteLine("клик");  // не отпишет: это другая лямбда
```

Если обработчик придётся отписывать, его сохраняют в переменную или делают методом:

```csharp
Action handler = () => Console.WriteLine("клик");
button.Clicked += handler;
button.Clicked -= handler;  // отписано

button.Clicked += OnClicked;
button.Clicked -= OnClicked;  // с методом тоже работает: делегаты равны
```

**Повторная подписка вызывает обработчик дважды.** Событие не проверяет дубликаты: два `+=` одного метода — две записи в списке.

**Исключение в обработчике** прерывает вызов остальных и долетает до кода, который возбудил событие. Издатель обычно об этом не подозревает, поэтому обработчики должны сами обрабатывать свои ошибки.

**Утечки памяти.** Подписка — это ссылка **от издателя к подписчику**: в списке события лежит делегат, а делегат держит объект подписчика (`Target`) или его захваченные переменные. Пока издатель жив и подписка не снята, сборщик мусора не может удалить подписчика.

![Ссылки при подписке на событие](event-references.svg "Издатель через список обработчиков держит подписчиков; пока подписка не снята, долгоживущий издатель не даёт их удалить")

Если издатель живёт недолго или столько же, сколько подписчик, это не проблема. Опасно, когда издатель **долгоживущий** (статический объект, сервис на всё время работы программы), а подписчики — **короткоживущие** (окно, запрос, временный объект): каждый новый подписчик остаётся в памяти навсегда. Правило: кто подписался — тот и отписывается, когда объект больше не нужен.

```quiz
id: lambda-unsubscribe
type: output
prompt: Что выведет код?
code: |
  var bell = new Bell();
  bell.Rang += () => Console.Write("динь ");
  bell.Rang -= () => Console.Write("динь ");
  bell.Ring();

  public class Bell
  {
      public event Action? Rang;

      public void Ring() => Rang?.Invoke();
  }
answer: "динь"
explain: |
  Вторая лямбда — новый объект-делегат, не равный первому, поэтому `-=` ничего не убирает. Чтобы отписаться, лямбду нужно сохранить в переменную.
variants:
  - code: |
      var bell = new Bell();
      Action handler = () => Console.Write("динь ");
      bell.Rang += handler;
      bell.Rang += handler;
      bell.Rang -= handler;
      bell.Ring();

      public class Bell
      {
          public event Action? Rang;

          public void Ring() => Rang?.Invoke();
      }
    answer: "динь"
    explain: |
      Обработчик подписан дважды — в списке две записи. `-=` убирает одну, вторая остаётся и вызывается.
```

```quiz
id: handler-exception
type: output
prompt: Что выведет код?
code: |
  var job = new Job();
  job.Done += () => Console.Write("1 ");
  job.Done += () => throw new InvalidOperationException();
  job.Done += () => Console.Write("3 ");
  try
  {
      job.Finish();
  }
  catch (InvalidOperationException)
  {
      Console.Write("ошибка");
  }

  public class Job
  {
      public event Action? Done;

      public void Finish() => Done?.Invoke();
  }
answer: "1 ошибка"
explain: |
  Обработчики вызываются по очереди. Исключение во втором прерывает вызов: третий не выполняется, а исключение выходит из `Finish` к вызвавшему коду.
variants:
  - code: |
      var job = new Job();
      job.Done += () => Console.Write("1 ");
      job.Done += () =>
      {
          try { throw new InvalidOperationException(); }
          catch (InvalidOperationException) { Console.Write("поймано "); }
      };
      job.Done += () => Console.Write("3 ");
      job.Finish();

      public class Job
      {
          public event Action? Done;

          public void Finish() => Done?.Invoke();
      }
    answer: "1 поймано 3"
    explain: |
      Второй обработчик сам поймал своё исключение, поэтому вызов события продолжился и третий обработчик выполнился.
```

:::level middle

**Во что превращается событие.** Объявление `public event Action? Paid;` компилятор разворачивает в закрытое поле-делегат и два открытых метода-аксессора `add` и `remove`. Снаружи `+=` и `-=` вызывают эти аксессоры, а внутри класса имя `Paid` означает само поле — поэтому его можно вызывать и сравнивать с `null`. Сгенерированные аксессоры потокобезопасны: они меняют поле через `Interlocked.CompareExchange` в цикле.

**Свои аксессоры.** Их можно написать вручную, как у свойства, — например, чтобы хранить обработчики в другом месте или логировать подписку:

```csharp
private Action? _changed;

public event Action Changed
{
    add { Console.WriteLine("подписка"); _changed += value; }
    remove { _changed -= value; }
}
```

Тогда вызвать `Changed` нельзя даже внутри класса — вызывают поле `_changed`.

**Почему `?.Invoke`, а не проверка на `null`.** Код `if (Paid != null) Paid(x);` читает поле дважды: другой поток может отписать последнего обработчика между проверкой и вызовом, и вызов получит `null`. `Paid?.Invoke(x)` читает поле один раз во временную переменную. Это работает, потому что делегаты неизменяемы: отписка создаёт новый объект, а прочитанный остаётся прежним.

**События в интерфейсах и статические события.** Интерфейс может объявлять событие: `event EventHandler? Changed;`. Статическое событие живёт всё время работы программы — это и есть долгоживущий издатель, на нём утечки особенно часты.

```quiz
id: custom-accessors
type: output
level: middle
prompt: Что выведет код?
code: |
  var s = new Source();
  Action a = () => Console.Write("A ");
  s.Changed += a;
  s.Changed += a;
  s.Changed -= a;
  s.Raise();

  public class Source
  {
      private Action? _changed;

      public event Action Changed
      {
          add { Console.Write("+ "); _changed += value; }
          remove { Console.Write("- "); _changed -= value; }
      }

      public void Raise() => _changed?.Invoke();
  }
answer: "+ + - A"
explain: |
  Каждый `+=` и `-=` снаружи вызывает аксессор `add` или `remove`. В поле остаётся один обработчик, его и вызывает `Raise`.
```

:::

::::

::::practice

```quiz
id: thermometer-task
type: code
lang: csharp
prompt: |
  Допишите метод `Report`: если температура выше `Limit`, он возбуждает событие `TooHot` с этой температурой. Если подписчиков нет, метод не должен бросать исключение.
starter: |
  public class Thermometer
  {
      public int Limit { get; init; } = 30;

      public event Action<int>? TooHot;

      public void Report(int temperature)
      {
      }
  }
tests: |
  var t = new Thermometer();
  t.Report(40);
  var got = new List<int>();
  t.TooHot += got.Add;
  t.Report(25);
  t.Report(31);
  t.Report(30);
  t.Report(45);
  Assert.Equal(new List<int> { 31, 45 }, got);
solution: |
  public class Thermometer
  {
      public int Limit { get; init; } = 30;

      public event Action<int>? TooHot;

      public void Report(int temperature)
      {
          if (temperature > Limit)
              TooHot?.Invoke(temperature);
      }
  }
explain: |
  Событие вызывает только сам класс. `?.Invoke` защищает от случая, когда подписчиков ещё нет и событие равно `null`.
variants:
  - prompt: |
      Допишите метод `Increment`: он увеличивает `Count` на 1 и, если `Count` стал равен `Target`, возбуждает событие `Reached` со значением `Count`. Если подписчиков нет, метод не должен бросать исключение.
    starter: |
      public class Counter
      {
          public int Count { get; private set; }
          public int Target { get; init; } = 3;

          public event Action<int>? Reached;

          public void Increment()
          {
          }
      }
    tests: |
      var c = new Counter { Target = 2 };
      c.Increment();
      c.Increment();
      var got = new List<int>();
      c.Reached += got.Add;
      c.Increment();
      Assert.Equal(new List<int>(), got);
      var d = new Counter { Target = 2 };
      d.Reached += got.Add;
      d.Increment();
      d.Increment();
      d.Increment();
      Assert.Equal(new List<int> { 2 }, got);
      Assert.Equal(3, d.Count);
    solution: |
      public class Counter
      {
          public int Count { get; private set; }
          public int Target { get; init; } = 3;

          public event Action<int>? Reached;

          public void Increment()
          {
              Count++;
              if (Count == Target)
                  Reached?.Invoke(Count);
          }
      }
    explain: |
      Событие возбуждается один раз — в момент, когда счётчик достиг цели. `?.Invoke` не даёт упасть, пока подписчиков нет.
```

```quiz
id: stock-task
type: code
lang: csharp
prompt: |
  Допишите метод `SetPrice`: он меняет `Price` и возбуждает событие `PriceChanged` по соглашениям .NET — `sender` равен самому объекту, данные в `PriceChangedEventArgs` (старая и новая цена). Если цена не изменилась, событие не возбуждается.
starter: |
  public class PriceChangedEventArgs(decimal oldPrice, decimal newPrice) : EventArgs
  {
      public decimal OldPrice { get; } = oldPrice;
      public decimal NewPrice { get; } = newPrice;
  }

  public class Stock
  {
      public decimal Price { get; private set; }

      public event EventHandler<PriceChangedEventArgs>? PriceChanged;

      public void SetPrice(decimal price)
      {
      }
  }
tests: |
  var s = new Stock();
  var log = new List<string>();
  s.PriceChanged += (sender, e) => log.Add($"{sender == s}:{e.OldPrice}->{e.NewPrice}");
  s.SetPrice(10m);
  s.SetPrice(10m);
  s.SetPrice(12m);
  Assert.Equal(new List<string> { "True:0->10", "True:10->12" }, log);
  Assert.Equal(12m, s.Price);
solution: |
  public class PriceChangedEventArgs(decimal oldPrice, decimal newPrice) : EventArgs
  {
      public decimal OldPrice { get; } = oldPrice;
      public decimal NewPrice { get; } = newPrice;
  }

  public class Stock
  {
      public decimal Price { get; private set; }

      public event EventHandler<PriceChangedEventArgs>? PriceChanged;

      public void SetPrice(decimal price)
      {
          if (price == Price)
              return;
          var old = Price;
          Price = price;
          PriceChanged?.Invoke(this, new PriceChangedEventArgs(old, price));
      }
  }
explain: |
  Старую цену запоминают до изменения, чтобы передать её в данные события. Событие возбуждают после изменения: обработчик, прочитавший `Price`, увидит уже новую цену.
variants:
  - prompt: |
      Допишите метод `Report`: если `percent` больше последнего сообщённого значения, он запоминает его в `Percent` и возбуждает событие `ProgressChanged` по соглашениям .NET — `sender` равен самому объекту, данные в `ProgressEventArgs`. Меньшие и равные значения игнорируются.
    starter: |
      public class ProgressEventArgs(int percent) : EventArgs
      {
          public int Percent { get; } = percent;
      }

      public class Download
      {
          public int Percent { get; private set; }

          public event EventHandler<ProgressEventArgs>? ProgressChanged;

          public void Report(int percent)
          {
          }
      }
    tests: |
      var d = new Download();
      var log = new List<string>();
      d.ProgressChanged += (sender, e) => log.Add($"{sender == d}:{e.Percent}");
      d.Report(10);
      d.Report(5);
      d.Report(10);
      d.Report(60);
      Assert.Equal(new List<string> { "True:10", "True:60" }, log);
      Assert.Equal(60, d.Percent);
    solution: |
      public class ProgressEventArgs(int percent) : EventArgs
      {
          public int Percent { get; } = percent;
      }

      public class Download
      {
          public int Percent { get; private set; }

          public event EventHandler<ProgressEventArgs>? ProgressChanged;

          public void Report(int percent)
          {
              if (percent <= Percent)
                  return;
              Percent = percent;
              ProgressChanged?.Invoke(this, new ProgressEventArgs(percent));
          }
      }
    explain: |
      Первым аргументом передают `this` — так обработчик знает, какая загрузка сообщила о прогрессе. Повторы и откаты отсекаются до вызова события.
```

::::

::::traps

- **Снаружи класса у события есть только `+=` и `-=`.** Вызвать его или присвоить `=` может только издатель.
- **Без подписчиков событие равно `null`** — вызывайте через `?.Invoke`.
- **Отписка новой лямбдой не работает**: это другой делегат. Сохраните обработчик в переменную или используйте метод.
- **Повторный `+=` подписывает ещё раз** — обработчик вызовется дважды.
- **Исключение в обработчике** прерывает остальные обработчики и выходит к издателю.
- **Подписка держит подписчика в памяти**, пока жив издатель. На долгоживущих издателях не забывайте отписываться.

::::

::::summary

```quiz
id: events-recall
type: recall
prompt: Что такое событие, чем оно отличается от поля-делегата, как принято объявлять события в .NET и чем опасна подписка?
answer: |
  **Событие** — член класса с `event` перед делегатом: издатель возбуждает его (`X?.Invoke(...)`), подписчики добавляют обработчики через `+=` и убирают через `-=`. Внутри это многоадресный делегат, без подписчиков — `null`.
  **Отличие от поля:** снаружи доступны только `+=` и `-=`; вызвать событие, присвоить `=` или прочитать его может только сам класс. Так подписчик не сотрёт чужие подписки и не возбудит событие от имени объекта. Компилятор делает из события закрытое поле и аксессоры `add`/`remove`.
  **Соглашения:** `EventHandler` / `EventHandler<TEventArgs>` с параметрами `(object? sender, TEventArgs e)`, данные — класс-наследник `EventArgs`, без данных — `EventArgs.Empty`; событие возбуждает `protected virtual void OnИмя(...)`.
  **Подписка:** лямбду можно отписать, только если она сохранена в переменную; повторный `+=` даёт двойной вызов; исключение обработчика прерывает остальные. Издатель держит ссылки на подписчиков — долгоживущий издатель без отписки приводит к утечке памяти.
```

::::

::::test

```quiz
id: test-event-roles
type: choice
part: "Событие: кто сообщает и кто слушает"
prompt: Кто может возбудить (вызвать) событие, объявленное как public event Action? Saved?
options:
  - "Только код внутри класса, где объявлено событие"
  - "Любой код, у которого есть ссылка на объект"
  - "Только подписчики"
  - "Только наследники класса"
answer: 0
explain: |
  Снаружи, в том числе в наследниках, доступны только `+=` и `-=`. Поэтому для наследников делают защищённый метод `OnSaved`, который возбуждает событие.
```

```quiz
id: test-event-vs-field
type: choice
part: "Событие: кто сообщает и кто слушает"
prompt: Какую ошибку предотвращает event по сравнению с открытым полем-делегатом?
options:
  - "Подписчик не может написать = вместо += и стереть чужие подписки"
  - "Обработчики выполняются быстрее"
  - "Событие нельзя вызвать дважды"
  - "Обработчики выполняются в отдельном потоке"
answer: 0
explain: |
  Поле-делегат снаружи можно перезаписать и вызвать. У события снаружи только подписка и отписка.
```

```quiz
id: test-event-order
type: output
part: "Событие: кто сообщает и кто слушает"
prompt: Что выведет код?
code: |
  var door = new Door();
  door.Opened += name => Console.Write($"{name}:1 ");
  door.Open("A");
  door.Opened += name => Console.Write($"{name}:2 ");
  door.Open("B");

  public class Door
  {
      public event Action<string>? Opened;

      public void Open(string who) => Opened?.Invoke(who);
  }
answer: "A:1 B:1 B:2"
explain: |
  При первом открытии подписан один обработчик, при втором — два, и они вызываются в порядке подписки.
variants:
  - code: |
      var door = new Door();
      Action<string> first = name => Console.Write($"{name}:1 ");
      door.Opened += first;
      door.Opened += name => Console.Write($"{name}:2 ");
      door.Open("A");
      door.Opened -= first;
      door.Open("B");

      public class Door
      {
          public event Action<string>? Opened;

          public void Open(string who) => Opened?.Invoke(who);
      }
    answer: "A:1 A:2 B:2"
    explain: |
      Первый обработчик сохранён в переменную, поэтому `-=` его убирает. При втором открытии остаётся только второй.
```

```quiz
id: test-invoke-null
type: choice
part: "Событие: кто сообщает и кто слушает"
prompt: Издатель возбуждает событие строкой Changed(); — без ?.Invoke. Что произойдёт, если подписчиков нет?
options:
  - "NullReferenceException: без подписчиков событие равно null"
  - "Ничего: событие без подписчиков просто пустое"
  - "Ошибка компиляции"
  - "Событие отложится до первой подписки"
answer: 0
explain: |
  Событие — многоадресный делегат, и пока в нём нет обработчиков, он равен `null`. Вызов `null`-делегата бросает исключение, поэтому пишут `Changed?.Invoke()`.
```

```quiz
id: test-eventhandler-params
type: choice
part: "EventHandler и соглашения"
prompt: Что передают в параметре sender обработчика EventHandler?
options:
  - "Объект, который возбудил событие"
  - "Объект-подписчик"
  - "Данные события"
  - "Делегат обработчика"
answer: 0
explain: |
  Издатель передаёт `this`. По `sender` один обработчик может понять, какой из нескольких издателей сообщил о событии.
```

```quiz
id: test-eventargs-empty
type: choice
part: "EventHandler и соглашения"
prompt: Событие объявлено как event EventHandler? Closed, данных у него нет. Как его принято возбуждать?
options:
  - "Closed?.Invoke(this, EventArgs.Empty);"
  - "Closed?.Invoke();"
  - "Closed?.Invoke(null, null);"
  - "Closed?.Invoke(EventArgs.Empty);"
answer: 0
explain: |
  `EventHandler` всегда принимает `sender` и `e`. Когда данных нет, передают готовый пустой объект `EventArgs.Empty`, а `sender` — сам объект.
```

```quiz
id: test-on-method
type: choice
part: "EventHandler и соглашения"
prompt: Зачем метод OnPriceChanged, который возбуждает событие PriceChanged, делают protected virtual?
options:
  - "Наследник не может вызвать событие базового класса напрямую, а через этот метод может возбудить его или дополнить логику"
  - "Иначе событие нельзя будет подписать снаружи"
  - "Так событие вызывается асинхронно"
  - "Это требование компилятора для событий"
answer: 0
explain: |
  Для наследника событие базового класса доступно только для `+=` и `-=`. Защищённый виртуальный метод даёт ему способ возбудить событие или переопределить, что происходит при нём.
```

```quiz
id: test-handler-sender
type: output
part: "EventHandler и соглашения"
prompt: Что выведет код?
code: |
  var a = new Lamp("кухня");
  var b = new Lamp("зал");
  a.Toggled += Report;
  b.Toggled += Report;
  b.Toggle();
  a.Toggle();

  void Report(object? sender, EventArgs e) => Console.Write(((Lamp)sender!).Room + " ");

  public class Lamp(string room)
  {
      public string Room { get; } = room;
      public event EventHandler? Toggled;

      public void Toggle() => Toggled?.Invoke(this, EventArgs.Empty);
  }
answer: "зал кухня"
explain: |
  Один обработчик подписан на обе лампы и по `sender` узнаёт, какая из них переключилась.
```

```quiz
id: test-unsubscribe-lambda
type: choice
part: "Подписка, отписка и утечки"
prompt: |
  Подписались так: `bus.Message += m => Log(m);`. Как правильно отписаться?
options:
  - "Никак: нужно было сохранить лямбду в переменную и отписывать её"
  - "bus.Message -= m => Log(m);"
  - "bus.Message = null;"
  - "bus.Message -= Log(m);"
answer: 0
explain: |
  Новая лямбда — другой объект-делегат, `-=` её не найдёт. Присвоить `null` снаружи нельзя — это событие.
```

```quiz
id: test-double-subscribe
type: output
part: "Подписка, отписка и утечки"
prompt: Что выведет код?
code: |
  var feed = new Feed();
  feed.Posted += Show;
  feed.Posted += Show;
  feed.Post("новость");

  void Show(string text) => Console.Write($"<{text}>");

  public class Feed
  {
      public event Action<string>? Posted;

      public void Post(string text) => Posted?.Invoke(text);
  }
answer: "<новость><новость>"
explain: |
  Событие не проверяет дубликаты: два `+=` одного метода — две записи в списке обработчиков.
variants:
  - code: |
      var feed = new Feed();
      feed.Posted += Show;
      feed.Posted -= Show;
      feed.Posted -= Show;
      feed.Posted += Show;
      feed.Post("новость");

      void Show(string text) => Console.Write($"<{text}>");

      public class Feed
      {
          public event Action<string>? Posted;

          public void Post(string text) => Posted?.Invoke(text);
      }
    answer: "<новость>"
    explain: |
      Второй `-=` убирает обработчик, которого уже нет, — это не ошибка. Последняя подписка добавляет одну запись.
```

```quiz
id: test-leak-direction
type: choice
part: "Подписка, отписка и утечки"
prompt: Короткоживущий объект подписался на событие статического сервиса и не отписался. Что происходит?
options:
  - "Сервис через список обработчиков держит ссылку на объект, и сборщик мусора не может его удалить"
  - "Объект удаляется, а при событии бросается исключение"
  - "Объект удаляется вместе с подпиской"
  - "Сервис удаляется вместе с объектом"
answer: 0
explain: |
  Делегат в списке события держит подписчика. Пока издатель жив и подписка не снята, подписчик остаётся в памяти.
```

```quiz
id: test-handler-throw
type: choice
part: "Подписка, отписка и утечки"
prompt: Второй из трёх обработчиков события бросил исключение. Что будет?
options:
  - "Третий обработчик не вызовется, исключение выйдет к коду, который возбудил событие"
  - "Третий обработчик вызовется, исключение будет проглочено"
  - "Событие отпишет второй обработчик и продолжит"
  - "Все обработчики будут вызваны заново"
answer: 0
explain: |
  Вызов события — последовательный вызов обработчиков. Исключение прерывает его, поэтому обработчики должны сами обрабатывать свои ошибки.
```

```quiz
id: test-field-like-event
type: choice
part: "Подписка, отписка и утечки"
level: middle
prompt: Во что компилятор превращает объявление public event Action? Changed;?
options:
  - "В закрытое поле-делегат и открытые аксессоры add и remove"
  - "В открытое поле-делегат с атрибутом"
  - "В свойство с get и set"
  - "В отдельный класс-наследник EventArgs"
answer: 0
explain: |
  Снаружи `+=` и `-=` вызывают `add` и `remove`, а внутри класса имя события означает само поле. Аксессоры можно написать и вручную.
```

```quiz
id: test-null-check-race
type: choice
part: "Подписка, отписка и утечки"
level: middle
prompt: Чем Changed?.Invoke() лучше, чем if (Changed != null) Changed(); при работе из нескольких потоков?
options:
  - "Поле читается один раз: последнего подписчика не могут отписать между проверкой и вызовом"
  - "?.Invoke блокирует событие на время вызова"
  - "?.Invoke вызывает обработчики параллельно"
  - "Ничем, это одно и то же"
answer: 0
explain: |
  В варианте с `if` поле читается дважды, и между чтениями другой поток может сделать его `null`. Делегаты неизменяемы, поэтому прочитанная один раз ссылка остаётся рабочей.
```

::::
