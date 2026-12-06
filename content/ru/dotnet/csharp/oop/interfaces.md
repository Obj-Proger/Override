---
id: csharp.oop.interfaces
title: Интерфейсы и абстрактные классы
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 8
requires: [csharp.oop.polymorphism]
quickCheck: [interface-variable, interface-new, explicit-impl, struct-interface-copy]
testMinutes: 6
---

::::warmup

```quiz
id: interface-variable
type: output
prompt: Что выведет код?
code: |
  INotifier notifier = new SmsNotifier();
  Console.WriteLine(notifier.Send("привет"));

  interface INotifier
  {
      string Send(string text);
  }

  class SmsNotifier : INotifier
  {
      public string Send(string text) => $"SMS: {text}";
  }
answer: "SMS: привет"
explain: |
  Переменная интерфейсного типа может хранить любой объект, который реализует интерфейс. Вызов уходит в реализацию настоящего объекта.
variants:
  - code: |
      INotifier notifier = new EmailNotifier();
      Console.WriteLine(notifier.Send("привет"));

      interface INotifier
      {
          string Send(string text);
      }

      class SmsNotifier : INotifier
      {
          public string Send(string text) => $"SMS: {text}";
      }

      class EmailNotifier : INotifier
      {
          public string Send(string text) => $"Email: {text}";
      }
    answer: "Email: привет"
    explain: |
      Код работает с `INotifier` и не знает конкретный класс. Подставили другую реализацию — поведение сменилось без изменения вызывающего кода.
```

::::

::::part Интерфейс — это контракт

Представь интернет-магазин, который принимает оплату картой и через СБП. Код оформления заказа должен уметь списать деньги. Но ему всё равно, **как именно** это происходит — картой или через СБП. Ему важно только одно: у способа оплаты есть метод «списать сумму».

Такое обещание «я умею вот это» в C# описывается **интерфейсом**. Интерфейс перечисляет методы и свойства, но не говорит, как они работают: тел у методов нет. Это как пункты договора: «исполнитель обязан уметь списать сумму и назвать себя».

Класс, который подписывается под этим договором, называется **реализующим интерфейс**. Он обязан написать все перечисленные методы и свойства.

```csharp
interface IPaymentGateway
{
    bool Charge(decimal amount);  // списать сумму
    string Name { get; }          // название способа оплаты
}

class CardGateway : IPaymentGateway
{
    public string Name => "Карта";
    public bool Charge(decimal amount) => amount <= 10_000;
}

class SbpGateway : IPaymentGateway
{
    public string Name => "СБП";
    public bool Charge(decimal amount) => true;
}
```

`CardGateway` и `SbpGateway` — совершенно разные классы, но оба реализуют `IPaymentGateway`. Значит, у обоих точно есть `Charge` и `Name`.

### Правила

- **Имя начинается с `I`.** Это соглашение: `IDisposable`, `IComparable`, `IEnumerable`.
- **Всё публичное.** Члены интерфейса публичные, и в классе их реализация тоже должна быть `public`.
- **Интерфейсов может быть сколько угодно.** Базовый класс у класса только один, а интерфейсов — сколько нужно: `class Order : IComparable, IDisposable`. Если есть и базовый класс, он пишется первым.
- **Объект интерфейса создать нельзя:** `new IPaymentGateway()` — ошибка, ведь у интерфейса нет кода. Но переменная типа интерфейса может хранить любой объект, который его реализует.
- **Реализовать нужно всё.** Если класс не написал хотя бы один член интерфейса, код не скомпилируется.

### Зачем это нужно

Код, которому нужен способ оплаты, принимает интерфейс, а не конкретный класс:

```csharp
class Checkout(IPaymentGateway gateway)
{
    public string Pay(decimal sum) => gateway.Charge(sum) ? $"Оплачено: {gateway.Name}" : "Отказ";
}
```

`Checkout` одинаково работает и с картой, и с СБП. Завтра появится оплата криптовалютой — достаточно написать новый класс, реализующий `IPaymentGateway`, а `Checkout` менять не придётся. А в тестах вместо настоящей оплаты можно передать заглушку, которая ничего не списывает.

На этой идее построено внедрение зависимостей (DI) в ASP.NET Core: классы получают интерфейсы, а какую реализацию подставить, решает настройка приложения.

```quiz
id: interface-new
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  IShape shape = new IShape();
  Console.WriteLine(shape.Area());

  interface IShape
  {
      double Area();
  }
answer: 1
explain: |
  Интерфейс — только контракт без реализации, его объект создать нельзя. Создают объект класса, который реализует интерфейс.
variants:
  - code: |
      IShape shape = new Square();
      Console.WriteLine(shape.Area());

      interface IShape
      {
          double Area();
          string Name { get; }
      }

      class Square : IShape
      {
          public double Area() => 4;
      }
    answer: [7, 10]
    explain: |
      `Square` объявил, что реализует `IShape`, но не реализовал свойство `Name`. Класс обязан реализовать все члены интерфейса.
```

::::

::::part Интерфейс или абстрактный класс

Интерфейс и абстрактный класс похожи: оба описывают, что должны уметь наследники, и объект ни того, ни другого создать нельзя. Но есть важные различия.

**Абстрактный класс** — это неполный класс. В нём могут быть поля, конструкторы, готовые методы. Наследник получает всё это и дописывает недостающее. Но базовый класс у типа может быть только один.

**Интерфейс** — это только список обязанностей. Полей и конструкторов в нём нет. Зато один класс может реализовать много интерфейсов, и интерфейсы могут реализовывать даже структуры.

| | Интерфейс | Абстрактный класс |
|---|---|---|
| Сколько можно у одного типа | сколько угодно | один |
| Поля (данные) | нет | есть |
| Конструкторы | нет | есть |
| Готовый код в методах | только методы по умолчанию (C# 8) | любые обычные методы |
| Модификаторы доступа членов | публичные | любые |
| Подходит структурам | да | нет |
| Смысл | «умеет» (`IComparable` — умеет сравниваться) | «является» (`Circle` — это `Shape`) |

Как выбирать:

- **Интерфейс** — когда разные, не связанные между собой типы должны уметь одно и то же. Или когда нужна зависимость, которую можно подменить: `ILogger`, `IRepository`, `IDisposable`.
- **Абстрактный класс** — когда у семейства похожих типов много общих данных и общего кода, а отличается лишь часть шагов. Например, `Stream` в .NET — абстрактный класс: общая логика у всех потоков данных одна, а чтение из файла и из сети устроено по-разному.

Часто используют оба: интерфейс задаёт договор, а абстрактный класс даёт удобную заготовку, от которой можно унаследоваться, чтобы не писать всё с нуля.

### Методы по умолчанию

С C# 8 интерфейс может содержать метод **с готовой реализацией**. Зачем? Представь, что интерфейс `ILogger` уже реализуют сотни классов в разных проектах. Если добавить в интерфейс новый метод без тела, все эти классы перестанут компилироваться. А с готовой реализацией им ничего не нужно менять:

```csharp
interface ILogger
{
    void Log(string message);
    void Warn(string message) => Log("ВНИМАНИЕ: " + message);  // готовая реализация
}
```

Особенность: метод по умолчанию можно вызвать только через переменную типа интерфейса (`ILogger logger`), а через переменную самого класса — нельзя.

```quiz
id: interface-or-abstract
type: choice
prompt: Нужно, чтобы и класс `Order`, и структура `Money` умели сравниваться между собой. Что подходит?
options:
  - "Интерфейс, например IComparable"
  - "Абстрактный класс Comparable"
  - "Общий базовый класс object"
  - "Статический класс с методом Compare"
answer: 0
explain: |
  Структура не может наследовать класс, а `Order` уже может иметь свой базовый класс. Интерфейс подходит обоим и описывает именно возможность «умеет сравниваться».
```

::::

::::part Явная реализация

Бывает, что два интерфейса требуют метод с одинаковым именем, но смысл у них разный. Например, `IFile.Save()` сохраняет в файл, а `IDatabase.Save()` — в базу данных. Класс хочет реализовать оба интерфейса. Как написать два метода `Save`?

Для этого метод реализуют **явно**: перед именем пишут имя интерфейса, а модификатор доступа не пишут.

```csharp
var doc = new Document();
// doc.Save();                           // ошибка: у самого класса такого метода нет
Console.WriteLine(((IFile)doc).Save());  // в файл
IDatabase db = doc;
Console.WriteLine(db.Save());            // в базу

interface IFile { string Save(); }
interface IDatabase { string Save(); }

class Document : IFile, IDatabase
{
    string IFile.Save() => "в файл";
    string IDatabase.Save() => "в базу";
}
```

Главное правило: явно реализованный метод **нельзя вызвать через переменную класса** — только через переменную типа интерфейса. `doc.Save()` не скомпилируется: компилятор не знает, какой из двух методов имеется в виду. А `db.Save()` работает: переменная типа `IDatabase`, значит, нужен метод `IDatabase.Save`.

Явную реализацию используют и тогда, когда метод нужен для интерфейса, но не должен мешаться в обычном использовании класса. Так в .NET спрятаны старые методы коллекций, которые оставлены только для совместимости.

```quiz
id: explicit-impl
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var printer = new Printer();
  IPrintable printable = printer;
  Console.WriteLine(printable.Print());
  Console.WriteLine(printer.Print());

  interface IPrintable
  {
      string Print();
  }

  class Printer : IPrintable
  {
      string IPrintable.Print() => "печать";
  }
answer: [4, 13]
explain: |
  `Print` реализован явно, поэтому у класса `Printer` такого публичного метода нет. Вызвать его можно только через переменную типа `IPrintable`, как в строке 3.
```

::::

::::part Структуры и интерфейсы: скрытая упаковка

Структура тоже может реализовать интерфейс. Но здесь есть ловушка.

Интерфейс — ссылочный тип. Переменная интерфейса хранит ссылку на объект в куче. А структура — значение, у неё нет своего места в куче. Поэтому, когда структуру кладут в переменную интерфейса, .NET делает **упаковку**: создаёт **копию** структуры в куче и хранит ссылку на эту копию.

Из-за этого изменение через интерфейс меняет копию, а не исходную структуру:

```csharp
var counter = new Counter();
ICounter boxed = counter;  // упаковка: в куче создаётся копия counter
boxed.Increment();         // увеличивается копия

Console.WriteLine(counter.Value);           // 0: оригинал не изменился
Console.WriteLine(((Counter)boxed).Value);  // 1: изменилась копия

interface ICounter
{
    void Increment();
}

struct Counter : ICounter
{
    public int Value;
    public void Increment() => Value++;
}
```

Выводы:

- это ещё одна причина делать структуры неизменяемыми — тогда неважно, копия перед тобой или оригинал;
- каждая упаковка выделяет память в куче, поэтому там, где важна скорость, структуры не передают через переменную интерфейса;
- обобщённые методы вроде `void Use<T>(T item) where T : ICounter` работают со структурой без упаковки. Об этом — в теме про обобщения.

```quiz
id: struct-interface-copy
type: output
prompt: Что выведет код?
code: |
  var counter = new Counter();
  ICounter boxed = counter;
  boxed.Increment();
  Console.WriteLine(counter.Value);

  interface ICounter { void Increment(); }

  struct Counter : ICounter
  {
      public int Value;
      public void Increment() => Value++;
  }
answer: "0"
explain: |
  `ICounter boxed = counter` упаковывает структуру: `boxed` ссылается на копию в куче. `Increment` меняет копию, `counter` остаётся прежним.
variants:
  - code: |
      var counter = new Counter();
      ICounter boxed = counter;
      boxed.Increment();
      Console.WriteLine(counter.Value);

      interface ICounter { void Increment(); }

      class Counter : ICounter
      {
          public int Value;
          public void Increment() => Value++;
      }
    answer: "1"
    explain: |
      Здесь `Counter` — класс. Присваивание копирует ссылку на тот же объект, упаковки нет, и изменение видно через `counter`.
  - code: |
      var counter = new Counter();
      ICounter boxed = counter;
      boxed.Increment();
      boxed.Increment();
      Console.WriteLine(((Counter)boxed).Value);

      interface ICounter { void Increment(); }

      struct Counter : ICounter
      {
          public int Value;
          public void Increment() => Value++;
      }
    answer: "2"
    explain: |
      Оба вызова меняют одну и ту же упакованную копию. Распаковка показывает её значение.
```

:::level middle

**Статические абстрактные члены** (C# 11). Интерфейс может потребовать от типа статический метод или оператор, например `static abstract T operator +(T a, T b);`. На этом построена обобщённая математика в .NET 7: интерфейс `INumber<T>` позволяет написать один метод `Sum<T>(T[] items) where T : INumber<T>`, который работает и с `int`, и с `decimal`.

**Скорость вызова через интерфейс.** Вызов метода через интерфейс чуть медленнее виртуального: .NET должен найти, где у этого типа лежит реализация интерфейса. Современный JIT запоминает результат поиска, а если точно знает тип объекта, вызывает метод напрямую. В обычном бизнес-коде разница незаметна.

**Интерфейс-маркер** — пустой интерфейс без методов, который просто помечает тип. Сейчас для этого чаще используют атрибуты.

```quiz
id: static-abstract
type: choice
level: middle
prompt: Что позволяют статические абстрактные члены интерфейсов (C# 11)?
options:
  - "Требовать от типа статические методы и операторы, например для обобщённой математики"
  - "Создавать объекты интерфейса"
  - "Объявлять поля в интерфейсе"
  - "Наследовать интерфейс от класса"
answer: 0
explain: |
  Благодаря им интерфейсы вроде `INumber<T>` требуют операторы `+`, `*` и т. п., и обобщённый код может считать над любым числовым типом.
```

:::

::::

::::practice

```quiz
id: interface-task
type: code
lang: csharp
prompt: |
  Реализуйте интерфейс `IDiscount` в двух классах: `PercentDiscount` уменьшает цену на заданный процент, `FixedDiscount` — на фиксированную сумму, но не ниже нуля.
starter: |
  public interface IDiscount
  {
      decimal Apply(decimal price);
  }

  public class PercentDiscount : IDiscount
  {
      private readonly decimal _percent;

      public PercentDiscount(decimal percent) => _percent = percent;

      public decimal Apply(decimal price)
      {
      }
  }

  public class FixedDiscount : IDiscount
  {
      private readonly decimal _amount;

      public FixedDiscount(decimal amount) => _amount = amount;

      public decimal Apply(decimal price)
      {
      }
  }
tests: |
  IDiscount percent = new PercentDiscount(10m);
  Assert.Equal(900m, percent.Apply(1000m));
  IDiscount fixedOne = new FixedDiscount(300m);
  Assert.Equal(700m, fixedOne.Apply(1000m));
  Assert.Equal(0m, fixedOne.Apply(200m));
solution: |
  public interface IDiscount
  {
      decimal Apply(decimal price);
  }

  public class PercentDiscount : IDiscount
  {
      private readonly decimal _percent;

      public PercentDiscount(decimal percent) => _percent = percent;

      public decimal Apply(decimal price) => price - price * _percent / 100;
  }

  public class FixedDiscount : IDiscount
  {
      private readonly decimal _amount;

      public FixedDiscount(decimal amount) => _amount = amount;

      public decimal Apply(decimal price) => Math.Max(0, price - _amount);
  }
explain: |
  Тесты работают с `IDiscount` и не знают, какая скидка внутри. Так в приложении можно хранить список скидок и применять их одинаково.
variants:
  - prompt: |
      Реализуйте интерфейс `IFormatter` в двух классах: `UpperFormatter` возвращает текст в верхнем регистре, `BracketFormatter` — текст в квадратных скобках.
    starter: |
      public interface IFormatter
      {
          string Format(string text);
      }

      public class UpperFormatter : IFormatter
      {
          public string Format(string text)
          {
          }
      }

      public class BracketFormatter : IFormatter
      {
          public string Format(string text)
          {
          }
      }
    tests: |
      IFormatter upper = new UpperFormatter();
      IFormatter bracket = new BracketFormatter();
      Assert.Equal("КОТ", upper.Format("кот"));
      Assert.Equal("[кот]", bracket.Format("кот"));
      Assert.Equal("[КОТ]", bracket.Format(upper.Format("кот")));
    solution: |
      public interface IFormatter
      {
          string Format(string text);
      }

      public class UpperFormatter : IFormatter
      {
          public string Format(string text) => text.ToUpper();
      }

      public class BracketFormatter : IFormatter
      {
          public string Format(string text) => $"[{text}]";
      }
    explain: |
      Обе реализации взаимозаменяемы для кода, который знает только `IFormatter`, и их можно комбинировать.
```

```quiz
id: implements-fill
type: fill
prompt: Вставьте объявление, чтобы класс `Report` наследовал `Document` и реализовывал `IPrintable`.
code: |
  class Report ___
  {
  }
answer: [": Document, IPrintable", ":Document, IPrintable", ": Document,IPrintable"]
explain: |
  После двоеточия первым идёт базовый класс, затем через запятую интерфейсы.
```

::::

::::traps

- **Объект интерфейса создать нельзя**, но переменная интерфейсного типа хранит любой реализующий объект.
- **Класс обязан реализовать все члены интерфейса**, кроме тех, у которых есть реализация по умолчанию.
- **Явно реализованный член вызывается только через интерфейс.**
- **Метод по умолчанию виден только через переменную интерфейсного типа.**
- **Структура в переменной интерфейса — это упаковка:** изменения уходят в копию.
- **Базовый класс в списке наследования идёт первым**, интерфейсы — после.

::::

::::summary

```quiz
id: interfaces-recall
type: recall
prompt: Что такое интерфейс, чем он отличается от абстрактного класса и что такое явная реализация?
answer: |
  **Интерфейс** — контракт: перечень методов, свойств, индексаторов и событий без реализации. Класс или структура реализует любое число интерфейсов и обязан дать реализацию всех членов. Переменная интерфейсного типа хранит любой реализующий объект — так код зависит от абстракции, а реализацию можно подменить (тесты, DI).
  **Отличия от абстрактного класса**: интерфейсов — сколько угодно, абстрактный класс — один; у интерфейса нет полей и конструкторов, члены публичные, подходит структурам. Интерфейс — «умеет», абстрактный класс — «является» с общим состоянием и кодом. С C# 8 интерфейсы могут иметь методы по умолчанию, видимые через интерфейсный тип.
  **Явная реализация** `string IFile.Save()` разводит одинаковые члены разных интерфейсов и скрывает член из публичного API класса: вызвать его можно только через интерфейс.
  Структура, присвоенная переменной интерфейса, упаковывается, и изменения через интерфейс меняют копию.
```

::::

::::test

```quiz
id: test-interface-many
type: choice
part: "Интерфейс — это контракт"
prompt: Сколько интерфейсов может реализовать класс?
options:
  - "Сколько угодно"
  - "Один"
  - "Два"
  - "Один, если у класса нет базового класса"
answer: 0
explain: |
  Ограничение «один» действует только для базового класса.
```

```quiz
id: test-interface-public
type: find-bug
part: "Интерфейс — это контракт"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  interface IGreeter
  {
      string Greet();
  }

  class Greeter : IGreeter
  {
      string Greet() => "Привет";
  }
answer: 8
explain: |
  Неявная реализация члена интерфейса должна быть `public`. Без модификатора метод `private`, и интерфейс остаётся нереализованным.
```

```quiz
id: test-interface-swap
type: choice
part: "Интерфейс — это контракт"
prompt: Почему сервис принимает в конструктор `IPaymentGateway`, а не `CardGateway`?
options:
  - "Чтобы подменять реализацию — другую платёжку или заглушку в тестах — не меняя сервис"
  - "Интерфейсы работают быстрее классов"
  - "Классы нельзя передавать в конструктор"
  - "Чтобы сервис мог создать объект интерфейса"
answer: 0
explain: |
  Зависимость от абстракции — основа внедрения зависимостей и модульных тестов.
```

```quiz
id: test-abstract-vs-interface-state
type: choice
part: "Интерфейс или абстрактный класс"
prompt: Что есть у абстрактного класса, но нет у интерфейса?
options:
  - "Поля и конструкторы"
  - "Методы"
  - "Свойства"
  - "Возможность иметь несколько реализаций"
answer: 0
explain: |
  Интерфейс не хранит состояние. Абстрактный класс может держать поля и инициализировать их в конструкторе.
```

```quiz
id: test-default-method-access
type: output
part: "Интерфейс или абстрактный класс"
prompt: Что выведет код?
code: |
  ILogger logger = new ConsoleLogger();
  logger.Warn("диск");

  interface ILogger
  {
      void Log(string message);
      void Warn(string message) => Log("ВНИМАНИЕ: " + message);
  }

  class ConsoleLogger : ILogger
  {
      public void Log(string message) => Console.WriteLine(message);
  }
answer: "ВНИМАНИЕ: диск"
explain: |
  `ConsoleLogger` не реализовал `Warn`, и вызывается реализация по умолчанию из интерфейса. Она в свою очередь вызывает `Log` класса.
```

```quiz
id: test-struct-interface-ok
type: choice
part: "Интерфейс или абстрактный класс"
prompt: Что может сделать структура?
options:
  - "Реализовать интерфейс"
  - "Унаследовать абстрактный класс"
  - "Унаследовать другую структуру"
  - "Быть базовым типом для класса"
answer: 0
explain: |
  Наследование для структур закрыто, а реализация интерфейсов — открыта.
```

```quiz
id: test-explicit-call
type: choice
part: "Явная реализация"
prompt: |
  Как вызвать метод, реализованный явно: `void IExport.Run()`?
options:
  - "Через переменную типа IExport или приведение ((IExport)obj).Run()"
  - "obj.Run()"
  - "obj.IExport.Run()"
  - "Никак, он недоступен"
answer: 0
explain: |
  Явная реализация не входит в публичные члены класса — только в контракт интерфейса.
```

```quiz
id: test-explicit-two
type: output
part: "Явная реализация"
prompt: Что выведет код?
code: |
  var doc = new Document();
  IDatabase db = doc;
  Console.WriteLine(db.Save());

  interface IFile { string Save(); }
  interface IDatabase { string Save(); }

  class Document : IFile, IDatabase
  {
      string IFile.Save() => "файл";
      string IDatabase.Save() => "база";
  }
answer: база
explain: |
  Для каждого интерфейса своя явная реализация. Через `IDatabase` вызывается его версия.
```

```quiz
id: test-explicit-why
type: choice
part: "Явная реализация"
prompt: Зачем используют явную реализацию интерфейса?
options:
  - "Чтобы развести одинаковые члены разных интерфейсов или скрыть член из публичного API класса"
  - "Чтобы метод работал быстрее"
  - "Чтобы метод стал статическим"
  - "Чтобы не реализовывать член вовсе"
answer: 0
explain: |
  Реализация всё равно нужна, просто доступна она только через интерфейсный тип.
```

```quiz
id: test-struct-boxing-interface
type: choice
part: "Структуры и интерфейсы: скрытая упаковка"
prompt: Что происходит при `IComparable c = 5;`?
options:
  - "Упаковка: int копируется в объект в куче"
  - "Ничего особенного: int и так ссылочный"
  - "Ошибка компиляции"
  - "Создаётся объект интерфейса IComparable"
answer: 0
explain: |
  Интерфейс — ссылочный тип, а `int` — значимый. Чтобы на значение можно было сослаться, оно упаковывается.
```

```quiz
id: test-struct-interface-modify
type: output
part: "Структуры и интерфейсы: скрытая упаковка"
prompt: Что выведет код?
code: |
  var light = new Light();
  ISwitch s = light;
  s.Toggle();
  Console.WriteLine(light.On);

  interface ISwitch { void Toggle(); }

  struct Light : ISwitch
  {
      public bool On;
      public void Toggle() => On = !On;
  }
answer: "False"
explain: |
  Присваивание структуры переменной интерфейса создаёт упакованную копию. `Toggle` меняет копию, исходная `light` выключена.
```

```quiz
id: test-generic-no-boxing
type: choice
part: "Структуры и интерфейсы: скрытая упаковка"
prompt: Как передать структуру в метод, который работает с её интерфейсом, без упаковки?
options:
  - "Через обобщённый метод с ограничением: void Use<T>(T item) where T : IMyInterface"
  - "Через параметр типа object"
  - "Через параметр интерфейсного типа"
  - "Никак, упаковка неизбежна"
answer: 0
explain: |
  JIT создаёт отдельную версию обобщённого метода для каждой структуры и вызывает методы напрямую, без обёртки в куче.
```

```quiz
id: test-static-abstract
type: choice
part: "Структуры и интерфейсы: скрытая упаковка"
level: middle
prompt: На чём построена обобщённая математика .NET 7, например INumber<T>?
options:
  - "На статических абстрактных членах интерфейсов"
  - "На методах расширения"
  - "На рефлексии"
  - "На наследовании от абстрактного класса Number"
answer: 0
explain: |
  Интерфейс требует от типа статические операторы, и обобщённый код может складывать и умножать значения любого числового `T`.
```

::::
