---
id: csharp.oop.records
title: Записи (record)
level: junior
tracks: [backend, fullstack]
minutes: 25
order: 12
requires: [csharp.oop.equality]
quickCheck: [record-equality, record-tostring, with-original, record-list-equality]
testMinutes: 6
---

::::warmup

```quiz
id: record-equality
type: output
prompt: Что выведет код?
code: |
  var a = new Point(1, 2);
  var b = new Point(1, 2);
  Console.WriteLine(a == b);

  record Point(int X, int Y);
answer: "True"
explain: |
  Для `record` компилятор генерирует сравнение по значению: `==`, `Equals` и `GetHashCode` смотрят на все свойства. У обычного класса результат был бы `False`.
variants:
  - code: |
      var a = new Point(1, 2);
      var b = new Point(1, 2);
      Console.WriteLine(ReferenceEquals(a, b));

      record Point(int X, int Y);
    answer: "False"
    explain: |
      `record` — по-прежнему класс: это два разных объекта. Равны они по значению, а не по ссылке.
  - code: |
      var a = new Point(1, 2);
      var b = new Point(2, 1);
      Console.WriteLine(a == b);

      record Point(int X, int Y);
    answer: "False"
    explain: |
      Запись сравнивает свойства попарно: `X` с `X`, `Y` с `Y`. У `a` `X` равен 1, а у `b` — 2, значит, записи разные, хоть набор чисел и тот же.
```

::::

::::part Запись — класс с равенством по значению

Чтобы класс `Money` сравнивался по данным, пришлось написать два десятка строк: два `Equals`, `GetHashCode`, операторы, `ToString`. Таких классов в программе много: адрес, сумма денег, ответ от сервера. Писать всё это каждый раз долго, и легко ошибиться.

**Запись (`record`)** — это класс, для которого компилятор пишет всё это сам.

```csharp
public record Person(string Name, int Age);
```

Это одна строка, и она называется **позиционной записью**: свойства перечислены в скобках по порядку, как параметры. По ней компилятор создаёт:

- свойства `Name` и `Age` с `get; init;` — их можно задать при создании, но не менять потом;
- конструктор `Person(string Name, int Age)`;
- `Equals`, `GetHashCode`, `==` и `!=`, которые сравнивают все свойства;
- `ToString`, который печатает содержимое;
- метод `Deconstruct` для разбора на переменные;
- поддержку выражения `with` (следующая часть).

```csharp
var anna = new Person("Анна", 30);
var copy = new Person("Анна", 30);

Console.WriteLine(anna == copy);  // True: равны по значению
Console.WriteLine(anna);          // Person { Name = Анна, Age = 30 }

var (name, age) = anna;  // Deconstruct: name = "Анна", age = 30
// anna.Age = 31;        // ошибка: свойство init, менять нельзя
```

`anna` и `copy` — два разных объекта, но `==` говорит `True`: у записи `==` сравнивает свойства, а не ссылки. А `Console.WriteLine` печатает содержимое, а не просто имя типа.

Запись можно написать и в обычном виде, со свойствами и методами — равенство и `ToString` всё равно сгенерируются:

```csharp
public record Product
{
    public required string Name { get; init; }
    public decimal Price { get; init; }

    public decimal PriceWithVat => Price * 1.2m;  // обычные члены тоже можно
}
```

Запись может наследоваться от другой записи: `record Employee(string Name, int Age, string Position) : Person(Name, Age);`. Но запись не может наследоваться от обычного класса, а обычный класс — от записи.

```quiz
id: record-tostring
type: output
prompt: Что выведет код?
code: |
  var book = new Book("Метро 2033", 2005);
  Console.WriteLine(book);

  record Book(string Title, int Year);
answer: "Book { Title = Метро 2033, Year = 2005 }"
explain: |
  Запись генерирует `ToString`: имя типа и все свойства в фигурных скобках. У обычного класса было бы просто `Book`.
variants:
  - code: |
      var city = new City("Казань", 1_300_000);
      Console.WriteLine(city);

      record City(string Name, int Population);
    answer: "City { Name = Казань, Population = 1300000 }"
    explain: |
      Сгенерированный `ToString` выводит имя типа и свойства. Число печатается обычным `ToString`, без разделителей разрядов.
```

::::

::::part with и неизменяемость

Свойства позиционной записи менять нельзя. А если заказ оплатили и нужен заказ с другим статусом? Для этого есть выражение **`with`**: оно создаёт **копию** объекта, в которой изменены указанные свойства. Исходный объект при этом остаётся прежним.

```csharp
var order = new Order("A-1", "Новый", 1500m);
var paid = order with { Status = "Оплачен" };

Console.WriteLine(order.Status);  // Новый: исходник не изменился
Console.WriteLine(paid.Status);   // Оплачен
Console.WriteLine(paid.Total);    // 1500: остальное скопировано

record Order(string Id, string Status, decimal Total);
```

Зачем вообще неизменяемые объекты? Их можно спокойно передать в любой метод, положить в `HashSet` или использовать как ключ словаря, отдать нескольким потокам сразу. Никто не изменит объект у тебя за спиной, потому что изменить его нельзя.

### Копия неглубокая

`with` копирует значения свойств, и только. Если свойство — ссылка на изменяемый объект, например список, то копия и оригинал будут ссылаться на **один и тот же** список:

```csharp
var team = new Team("Бэкенд", new List<string> { "Анна" });
var clone = team with { };

clone.Members.Add("Борис");
Console.WriteLine(team.Members.Count);  // 2: список общий

record Team(string Name, List<string> Members);
```

![Неглубокая копия with](record-with.svg "with копирует ссылку на список, а не сам список")

По той же причине записи со списками сравниваются по **ссылкам на списки**. Запись сравнивает свойства через их `Equals`, а `List<T>` не переопределяет `Equals` — значит, списки равны, только если это один и тот же список. Две команды с одинаковыми участниками в разных списках не будут равны.

```quiz
id: with-original
type: output
prompt: Что выведет код?
code: |
  var user = new User("anna", "user");
  var admin = user with { Role = "admin" };
  Console.WriteLine(user.Role + " " + admin.Role);

  record User(string Login, string Role);
answer: "user admin"
explain: |
  `with` создаёт новый объект с изменённым свойством. Исходная запись не меняется.
variants:
  - code: |
      var user = new User("anna", "user");
      var admin = user with { Role = "admin" };
      Console.WriteLine(user == admin);

      record User(string Login, string Role);
    answer: "False"
    explain: |
      Копия отличается свойством `Role`, а равенство записи сравнивает все свойства.
  - code: |
      var user = new User("anna", "user");
      var same = user with { };
      Console.WriteLine(user == same);

      record User(string Login, string Role);
    answer: "True"
    explain: |
      `with { }` создаёт копию без изменений: это другой объект, но с теми же значениями, и запись сравнивает по значению.
```

```quiz
id: record-list-equality
type: output
prompt: Что выведет код?
code: |
  var a = new Team("QA", new List<string> { "Анна" });
  var b = new Team("QA", new List<string> { "Анна" });
  Console.WriteLine(a == b);

  record Team(string Name, List<string> Members);
answer: "False"
explain: |
  Запись сравнивает свойства через их `Equals`. У `List<string>` он не переопределён и сравнивает ссылки, а списки — разные объекты.
variants:
  - code: |
      var members = new List<string> { "Анна" };
      var a = new Team("QA", members);
      var b = new Team("QA", members);
      Console.WriteLine(a == b);

      record Team(string Name, List<string> Members);
    answer: "True"
    explain: |
      Обе записи ссылаются на один и тот же список, поэтому его сравнение по ссылке даёт `true`, и записи равны.
```

::::

::::part record struct и выбор типа

Запись бывает и структурой:

```csharp
public record struct Point(int X, int Y);                              // изменяемая: свойства get; set;
public readonly record struct Money(decimal Amount, string Currency);  // неизменяемая: get; init;
```

`record struct` получает те же `Equals`, `==`, `ToString` и `with`, но остаётся структурой: копируется при присваивании и не создаёт отдельного объекта в куче.

Внимание, ловушка: свойства позиционной `record struct` **можно менять** (`get; set;`), в отличие от обычной записи. Неизменяемой её делает слово `readonly`.

Сравнение у `record struct` быстрое: компилятор пишет его сам, и медленный стандартный `ValueType.Equals` с рефлексией не используется.

`record` без уточнения — то же, что `record class`.

Когда что выбирать:

| Нужно | Тип |
|---|---|
| Данные, которые сравниваются по значению: объекты для передачи данных (DTO), ответы API, сообщения, «деньги», «адрес» | `record` |
| То же, но маленькое и часто создаваемое: координаты, диапазон | `readonly record struct` |
| Объект со своей личностью, данные которого меняются: заказ, пользователь, счёт | обычный `class` |
| Маленькое значение без нужды в сгенерированных членах | `struct` |

**Почему записи не подходят для заказов и пользователей.** Пользователь, который сменил имя, — всё ещё тот же пользователь. А запись с другим именем — уже другое значение, не равное прежнему. Кроме того, хеш-код записи зависит от всех свойств: изменили свойство — и объект «потерялся» в `HashSet`. Такие объекты называют **сущностями** и для них берут обычные классы (например, для моделей Entity Framework — библиотеки для работы с базой данных).

```quiz
id: record-struct-mutable
type: output
prompt: Что выведет код?
code: |
  var p = new Point(1, 2);
  p.X = 10;
  Console.WriteLine(p);

  record struct Point(int X, int Y);
answer: "Point { X = 10, Y = 2 }"
explain: |
  У позиционной `record struct` свойства `get; set;` — их можно менять. Неизменяемой её сделал бы модификатор `readonly`.
```

:::level middle

**Что ещё генерирует компилятор.** Защищённый виртуальный `EqualityContract` — тип записи. `Equals` сравнивает и его, поэтому запись `Person` никогда не равна записи-наследнику `Employee` с теми же полями: равенство симметрично. Для `with` генерируется конструктор копирования и скрытый метод клонирования; если объявить свой конструктор копирования `protected Person(Person original)`, `with` будет использовать его.

**`PrintMembers`.** `ToString` вызывает защищённый `PrintMembers(StringBuilder)`. Его можно переопределить, например, чтобы не выводить пароль в журнал.

**Свой `Equals` в записи.** Можно объявить `public virtual bool Equals(Person? other)` — компилятор возьмёт его вместо сгенерированного. Так делают, например, чтобы сравнивать списки по содержимому. `GetHashCode` тогда тоже пишут сами.

```quiz
id: equality-contract
type: output
level: middle
prompt: Что выведет код?
code: |
  Person a = new Person("Анна");
  Person b = new Employee("Анна");
  Console.WriteLine(a == b);

  record Person(string Name);
  record Employee(string Name) : Person(Name);
answer: "False"
explain: |
  Сгенерированный `Equals` сравнивает ещё и `EqualityContract` — настоящий тип записи. `Person` и `Employee` — разные типы, поэтому записи не равны, хотя `Name` совпадает.
```

:::

::::

::::practice

```quiz
id: with-task
type: code
lang: csharp
prompt: |
  Допишите метод `Discount`: он возвращает **новый** товар с ценой, уменьшенной на `percent` процентов. Исходный товар меняться не должен. Используйте `with`.
starter: |
  public record Product(string Name, decimal Price);

  public static class Shop
  {
      public static Product Discount(Product product, decimal percent)
      {
      }
  }
tests: |
  var milk = new Product("Молоко", 100m);
  var cheap = Shop.Discount(milk, 20m);
  Assert.Equal(new Product("Молоко", 80m), cheap);
  Assert.Equal(100m, milk.Price);
  Assert.Equal(milk, Shop.Discount(milk, 0m));
solution: |
  public record Product(string Name, decimal Price);

  public static class Shop
  {
      public static Product Discount(Product product, decimal percent) =>
          product with { Price = product.Price - product.Price * percent / 100 };
  }
explain: |
  `with` создаёт копию с новой ценой, а исходная запись не меняется. `Assert.Equal` сравнивает записи по значению, поэтому новый `Product("Молоко", 80m)` равен результату.
variants:
  - prompt: |
      Допишите метод `Move`: он возвращает **новую** точку, сдвинутую на `dx` и `dy`. Исходная точка меняться не должна. Используйте `with`.
    starter: |
      public record Point(int X, int Y);

      public static class Geometry
      {
          public static Point Move(Point point, int dx, int dy)
          {
          }
      }
    tests: |
      var start = new Point(1, 2);
      var moved = Geometry.Move(start, 3, -1);
      Assert.Equal(new Point(4, 1), moved);
      Assert.Equal(new Point(1, 2), start);
      Assert.Equal(start, Geometry.Move(start, 0, 0));
    solution: |
      public record Point(int X, int Y);

      public static class Geometry
      {
          public static Point Move(Point point, int dx, int dy) =>
              point with { X = point.X + dx, Y = point.Y + dy };
      }
    explain: |
      В `with` можно менять несколько свойств сразу. Исходная запись остаётся прежней, а равенство по значению позволяет сравнить результат с ожидаемой точкой.
```

```quiz
id: record-declare-fill
type: fill
prompt: Вставьте ключевое слово, чтобы тип получил сравнение по значению, ToString с содержимым и поддержку with.
code: |
  public ___ Address(string City, string Street);
answer: ["record", "record class"]
explain: |
  Позиционная запись одной строкой объявляет свойства, конструктор и все сгенерированные члены.
```

::::

::::traps

- **`record` — это класс:** две равные записи — всё равно два объекта, `ReferenceEquals` даст `false`.
- **`with` делает неглубокую копию:** список внутри общий у копии и оригинала.
- **Записи со списками сравниваются по ссылкам на списки**, а не по содержимому.
- **Позиционная `record struct` изменяемая**, неизменяемая — `readonly record struct`.
- **Запись не подходит для сущностей с идентичностью** — заказов, пользователей, моделей EF.
- **Записи наследуются только от записей.**

::::

::::summary

```quiz
id: records-recall
type: recall
prompt: Что такое record, что для него генерирует компилятор, как работает with и когда запись не стоит использовать?
answer: |
  **`record`** — класс (или `record struct` — структура) с равенством по значению. Позиционная запись `record Person(string Name, int Age)` получает свойства `get; init;`, конструктор, `Equals`/`GetHashCode`/`==`/`!=` по всем свойствам (и по типу записи), `ToString` вида `Person { Name = Анна, Age = 30 }`, `Deconstruct` и поддержку `with`.
  **`with`** создаёт копию с изменёнными свойствами, оригинал не меняется. Копия неглубокая: ссылочные свойства, например списки, общие.
  Свойства в равенстве сравниваются своим `Equals`, поэтому списки — по ссылке. Позиционная `record struct` изменяема, `readonly record struct` — нет.
  Записи хороши для данных: DTO, сообщений, значений вроде денег и адреса. Для сущностей с идентичностью и меняющимся состоянием (пользователь, заказ, модели EF) нужен обычный класс: их равенство не определяется значениями полей, а меняющийся хеш ломает хеш-коллекции.
```

::::

::::test

```quiz
id: test-record-is-class
type: choice
part: "Запись — класс с равенством по значению"
prompt: Чем является `record Person(string Name);` с точки зрения системы типов?
options:
  - "Ссылочным типом — классом со сгенерированными членами"
  - "Значимым типом — структурой"
  - "Интерфейсом"
  - "Кортежем"
answer: 0
explain: |
  `record` — то же, что `record class`. Значимой запись становится только как `record struct`.
```

```quiz
id: test-record-generated
type: multi
part: "Запись — класс с равенством по значению"
prompt: Что компилятор генерирует для позиционной записи `record Point(int X, int Y)`?
options:
  - "Свойства X и Y с get и init"
  - "Equals, GetHashCode и операторы == и !="
  - "ToString с именами и значениями свойств"
  - "Методы сериализации в JSON"
answer: [0, 1, 2]
explain: |
  Ещё генерируются конструктор и `Deconstruct`. Сериализацией занимается отдельная библиотека, запись для неё ничего не генерирует.
```

```quiz
id: test-record-init
type: find-bug
part: "Запись — класс с равенством по значению"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var p = new Person("Анна", 30);
  Console.WriteLine(p.Name);
  p.Age = 31;
  Console.WriteLine(p);

  record Person(string Name, int Age);
answer: [3, 6]
explain: |
  Свойства позиционной записи — `init`: их задают только при создании. Чтобы получить запись с другим возрастом, пишут `p with { Age = 31 }`.
```

```quiz
id: test-record-deconstruct
type: output
part: "Запись — класс с равенством по значению"
prompt: Что выведет код?
code: |
  var size = new Size(1920, 1080);
  var (w, h) = size;
  Console.WriteLine(w - h);

  record Size(int Width, int Height);
answer: "840"
explain: |
  Позиционная запись получает `Deconstruct`, и её можно разобрать на переменные в порядке параметров.
```

```quiz
id: test-with-copy
type: output
part: "with и неизменяемость"
prompt: Что выведет код?
code: |
  var draft = new Doc("Отчёт", 1);
  var next = draft with { Version = draft.Version + 1 };
  Console.WriteLine($"{draft.Version} {next.Version}");

  record Doc(string Title, int Version);
answer: "1 2"
explain: |
  `with` создаёт новый объект, исходник не меняется.
```

```quiz
id: test-with-shallow
type: output
part: "with и неизменяемость"
prompt: Что выведет код?
code: |
  var a = new Cart("Анна", new List<string> { "чай" });
  var b = a with { Owner = "Борис" };
  b.Items.Add("кофе");
  Console.WriteLine(a.Items.Count);

  record Cart(string Owner, List<string> Items);
answer: "2"
explain: |
  `with` копирует ссылку на список, а не сам список. Обе корзины делят один список.
```

```quiz
id: test-immutable-benefit
type: choice
part: "with и неизменяемость"
prompt: Чем удобны неизменяемые объекты?
options:
  - "Их можно передавать и хранить где угодно, не боясь, что кто-то изменит их состояние"
  - "Они занимают меньше памяти"
  - "Их не нужно создавать через new"
  - "Они не попадают в сборку мусора"
answer: 0
explain: |
  Неизменяемый объект безопасно класть в ключи словаря, отдавать нескольким потокам и кэшировать.
```

```quiz
id: test-record-list-ref
type: choice
part: "with и неизменяемость"
prompt: |
  Две записи `record Group(string Name, List<string> Users)` созданы с одинаковыми именами и с разными списками, в которых одинаковые элементы. Равны ли записи?
options:
  - "Нет: свойство-список сравнивается по ссылке, а списки разные"
  - "Да: запись сравнивает списки по содержимому"
  - "Да: запись сравнивает только первое свойство"
  - "Код не скомпилируется: в записи нельзя хранить список"
answer: 0
explain: |
  `List<T>` не переопределяет `Equals`. Для сравнения по содержимому в записи пишут свой `Equals`.
```

```quiz
id: test-readonly-record-struct
type: choice
part: "record struct и выбор типа"
prompt: Чем `readonly record struct` отличается от `record struct`?
options:
  - "Свойства позиционной readonly record struct только для инициализации, а у record struct их можно менять"
  - "readonly record struct — ссылочный тип"
  - "У record struct нет сравнения по значению"
  - "Ничем, это синонимы"
answer: 0
explain: |
  Позиционная `record struct` получает свойства `get; set;`, а `readonly` делает их `get; init;`.
```

```quiz
id: test-record-for-entity
type: choice
part: "record struct и выбор типа"
prompt: Почему модель пользователя для Entity Framework обычно делают классом, а не записью?
options:
  - "У пользователя есть идентичность и меняющееся состояние, а запись равна другой по значениям всех полей"
  - "Entity Framework не умеет работать со свойствами"
  - "Записи нельзя хранить в базе данных"
  - "Классы быстрее записей"
answer: 0
explain: |
  Пользователь, сменивший почту, — тот же пользователь. Для записи это было бы другое значение, а меняющийся хеш сломал бы хеш-коллекции.
```

```quiz
id: test-record-struct-copy
type: output
part: "record struct и выбор типа"
prompt: Что выведет код?
code: |
  var a = new Point(1, 1);
  var b = a;
  b.X = 5;
  Console.WriteLine(a.X);

  record struct Point(int X, int Y);
answer: "1"
explain: |
  `record struct` — значимый тип: `b = a` копирует значение, и изменение `b` не затрагивает `a`.
```

```quiz
id: test-equality-contract
type: choice
part: "record struct и выбор типа"
level: middle
prompt: Почему запись `Person("Анна")` не равна записи-наследнику `Employee("Анна")`?
options:
  - "Сгенерированный Equals сравнивает и тип записи через EqualityContract"
  - "Наследник всегда имеет другой хеш-код случайно"
  - "Записи сравниваются по ссылке"
  - "Они равны, это одно значение"
answer: 0
explain: |
  Так равенство остаётся симметричным: иначе `Person` мог бы считать себя равным `Employee`, а наоборот — нет.
```

::::
