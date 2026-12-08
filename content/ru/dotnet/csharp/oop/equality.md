---
id: csharp.oop.equality
title: "Равенство объектов: Equals, GetHashCode, =="
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 11
requires: [csharp.oop.solid]
quickCheck: [class-equals-default, string-object-equals, hash-contract, struct-eq-operator]
testMinutes: 6
---

::::warmup

```quiz
id: class-equals-default
type: output
prompt: Что выведет код?
code: |
  var a = new Point { X = 1, Y = 2 };
  var b = new Point { X = 1, Y = 2 };
  Console.WriteLine(a == b);

  class Point
  {
      public int X { get; init; }
      public int Y { get; init; }
  }
answer: "False"
explain: |
  `Point` — класс без своего сравнения. Для классов `==` по умолчанию сравнивает ссылки: это два разных объекта, хоть и с одинаковыми полями.
variants:
  - code: |
      var a = new Point { X = 1, Y = 2 };
      var b = a;
      Console.WriteLine(a == b);

      class Point
      {
          public int X { get; init; }
          public int Y { get; init; }
      }
    answer: "True"
    explain: |
      `b = a` копирует ссылку: обе переменные указывают на один объект, и сравнение ссылок даёт `True`.
  - code: |
      var a = new Point { X = 1, Y = 2 };
      var b = new Point { X = 1, Y = 2 };
      Console.WriteLine(a.Equals(b));

      class Point
      {
          public int X { get; init; }
          public int Y { get; init; }
      }
    answer: "False"
    explain: |
      `Equals`, унаследованный от `object`, для классов тоже сравнивает ссылки. Чтобы сравнивать по полям, его переопределяют.
```

::::

::::part Два вида равенства

Когда мы спрашиваем «равны ли `a` и `b`», можно иметь в виду две разные вещи:

- **ссылочное равенство** — `a` и `b` указывают на **один и тот же** объект в памяти;
- **равенство по значению** — это **разные** объекты, но данные в них одинаковые. Например, две купюры по 100 рублей — разные купюры, но по ценности равны.

![Ссылочное равенство и равенство по значению](equality-kinds.svg "a и c — один объект, a и b — два объекта с одинаковыми данными")

В C# сравнивают двумя способами: оператором `==` и методом `Equals`. Что именно они проверяют по умолчанию, зависит от типа:

| Тип | `==` по умолчанию | `Equals` по умолчанию |
|---|---|---|
| Класс | сравнивает ссылки | сравнивает ссылки |
| Структура | не определён: ошибка компиляции | сравнивает все поля |
| `string` | сравнивает содержимое | сравнивает содержимое |
| `int`, `double`, `bool`… | сравнивает значения | сравнивает значения |

`string` — класс, но для него переопределены и `Equals`, и оператор `==`, поэтому строки сравниваются по тексту.

**Проверить именно ссылки** можно всегда, независимо от переопределений: `ReferenceEquals(a, b)`.

### `==` и `Equals` выбираются по-разному

Это важная деталь, на которой часто ловят:

- оператор `==` выбирает **компилятор**, глядя на **тип переменных**;
- `Equals` — виртуальный метод, как в теме про полиморфизм. Какая версия вызовется, решается во время работы, по **настоящему типу объекта**.

```csharp
string s1 = "кот";
string s2 = new string(new[] { 'к', 'о', 'т' });
object o1 = s1;
object o2 = s2;

Console.WriteLine(s1 == s2);       // True:  == для string сравнивает текст
Console.WriteLine(o1 == o2);       // False: == для object сравнивает ссылки
Console.WriteLine(o1.Equals(o2));  // True:  Equals виртуальный, сработала версия string
```

Разберём вторую строку. Переменные `o1` и `o2` объявлены как `object`. Компилятор видит `object == object` и выбирает сравнение ссылок. А это два разных объекта-строки, поэтому `False` — хотя текст одинаковый.

В третьей строке вызывается `Equals`. Он виртуальный, поэтому выполняется версия настоящего типа — `string`, и она сравнивает текст.

Вывод: если тип значения заранее неизвестен (переменная `object` или обобщённый код), сравнивают через `Equals`, а не через `==`.

```quiz
id: string-object-equals
type: output
prompt: Что выведет код?
code: |
  object a = "abc";
  object b = new string(new[] { 'a', 'b', 'c' });
  Console.WriteLine(a == b);
answer: "False"
explain: |
  Переменные объявлены как `object`, и компилятор выбрал `==` для `object` — сравнение ссылок. Это два разных объекта строки, хоть текст и совпадает.
variants:
  - code: |
      object a = "abc";
      object b = new string(new[] { 'a', 'b', 'c' });
      Console.WriteLine(a.Equals(b));
    answer: "True"
    explain: |
      `Equals` виртуальный: вызывается версия `string`, которая сравнивает текст.
  - code: |
      string a = "abc";
      string b = new string(new[] { 'a', 'b', 'c' });
      Console.WriteLine(a == b);
    answer: "True"
    explain: |
      Для переменных типа `string` компилятор выбрал перегруженный `==`, который сравнивает текст.
```

::::

::::part Переопределение Equals и GetHashCode

По умолчанию объекты класса равны, только если это один и тот же объект. Но для некоторых классов это неудобно. Две суммы «100 RUB», созданные в разных местах, по смыслу равны, а `Equals` скажет `False`.

Чтобы объекты сравнивались по данным, в классе переопределяют два метода: **`Equals`** и **`GetHashCode`**. Всегда оба вместе — почему, станет ясно ниже.

```csharp
var a = new Money(100, "RUB");
var b = new Money(100, "RUB");
Console.WriteLine(a.Equals(b));  // True

public class Money : IEquatable<Money>
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public bool Equals(Money? other) =>
        other is not null && Amount == other.Amount && Currency == other.Currency;

    public override bool Equals(object? obj) => Equals(obj as Money);

    public override int GetHashCode() => HashCode.Combine(Amount, Currency);
}
```

Здесь три метода:

- **`Equals(Money? other)`** — сравнение с другим объектом `Money`. Он сравнивает сумму и валюту. Этот метод требует интерфейс `IEquatable<Money>` — так класс сообщает, что умеет сравниваться с объектами своего типа.
- **`Equals(object? obj)`** — переопределение метода из `object`. Его вызывает код, который не знает точный тип, например коллекции. `obj as Money` превращает объект в `Money`, а если там что-то другое, даёт `null`, и сравнение вернёт `false`.
- **`GetHashCode`** — возвращает число, построенное из данных объекта. `HashCode.Combine(Amount, Currency)` смешивает сумму и валюту в одно число.

### Зачем нужен `GetHashCode`

`Dictionary` и `HashSet` не сравнивают новый объект со всеми подряд — это было бы медленно. Сначала они вычисляют его хеш-код и по нему сразу находят небольшую группу подходящих объектов. И только внутри этой группы вызывают `Equals`. Подробно это устройство разобрано в теме про `Dictionary`.

Отсюда правила, которые обязан соблюдать `GetHashCode`:

1. Если `a.Equals(b)` — то хеш-коды **обязаны совпадать**.
2. Обратное не нужно: у разных объектов хеш может совпасть (коллизия).
3. Пока объект лежит в хеш-таблице, хеш не должен меняться.

Что будет, если переопределить только `Equals` и забыть `GetHashCode`? Останется `GetHashCode` из `object`, а он у каждого объекта свой. Две равные суммы получат разные хеш-коды, `HashSet` будет искать их в разных группах и до `Equals` даже не дойдёт. Итог: в `HashSet` окажутся два «одинаковых» объекта. Компилятор об этом предупреждает.

Для хеш-кода берут те же поля, что сравниваются в `Equals`. И лучше, чтобы эти поля не менялись. Если изменить поле объекта, который уже лежит в `HashSet`, его хеш-код станет другим, и коллекция будет искать объект не в той группе — то есть больше его не найдёт.

```quiz
id: hash-contract
type: choice
prompt: Какое правило обязательно для пары Equals и GetHashCode?
options:
  - "Если объекты равны по Equals, их хеш-коды обязаны совпадать"
  - "Если хеш-коды совпадают, объекты обязаны быть равны"
  - "У разных объектов хеш-коды всегда разные"
  - "GetHashCode должен возвращать адрес объекта в памяти"
answer: 0
explain: |
  Хеш-таблица сначала ищет по хешу, а потом сравнивает через `Equals`. Если у равных объектов хеши разные, таблица ищет не в том месте. Совпадение хешей у разных объектов допустимо — это коллизия.
```

```quiz
id: hashset-no-gethashcode
type: output
prompt: |
  Что выведет код? `HashSet` хранит только уникальные элементы и при добавлении сначала сравнивает хеш-коды.
code: |
  var set = new HashSet<Tag>();
  set.Add(new Tag("cs"));
  set.Add(new Tag("cs"));
  Console.WriteLine(set.Count);

  class Tag(string name)
  {
      public string Name { get; } = name;
      public override bool Equals(object? obj) => obj is Tag t && t.Name == Name;
  }
answer: "2"
explain: |
  `Equals` переопределён, а `GetHashCode` — нет. У двух объектов разные хеши от `object`, `HashSet` ищет в разных местах и до `Equals` не доходит.
variants:
  - code: |
      var set = new HashSet<Tag>();
      set.Add(new Tag("cs"));
      set.Add(new Tag("cs"));
      Console.WriteLine(set.Count);

      class Tag(string name)
      {
          public string Name { get; } = name;
          public override bool Equals(object? obj) => obj is Tag t && t.Name == Name;
          public override int GetHashCode() => Name.GetHashCode();
      }
    answer: "1"
    explain: |
      Теперь у равных объектов одинаковый хеш. `HashSet` находит первый тег, сравнивает через `Equals` и второй не добавляет.
```

::::

::::part Оператор == и ToString

Переопределённый `Equals` **не меняет** оператор `==`. Для класса `==` по-прежнему сравнивает ссылки: `a == b` для двух сумм из примера выше даст `False`, хотя `a.Equals(b)` — `True`.

Если нужно, чтобы и `==` сравнивал по данным, его объявляют в классе отдельно. Это называется перегрузкой оператора. `==` и `!=` перегружают только парой:

```csharp
public static bool operator ==(Money? left, Money? right) => Equals(left, right);
public static bool operator !=(Money? left, Money? right) => !Equals(left, right);
```

Внутри используется статический метод `object.Equals(left, right)`. Он сам разбирается с `null`: два `null` равны, `null` и объект — не равны, а в остальных случаях он вызывает `left.Equals(right)`.

Перегружать `==` стоит для типов-значений по смыслу — денег, координат, идентификаторов. Для сущностей вроде «заказ» или «пользователь» обычно оставляют сравнение ссылок или сравнивают по `Id`.

### Структуры

У структур всё наоборот. `Equals` уже сравнивает все поля. А вот оператора `==` у структуры нет вообще: `a == b` не скомпилируется, пока его не объявить.

К тому же стандартный `Equals` структуры медленный: в общем случае он перебирает поля через рефлексию (разбирает тип во время работы программы) и упаковывает аргумент. Поэтому в структурах, которые часто сравнивают, реализуют `IEquatable<T>` и объявляют операторы `==` и `!=`.

### ToString

**`ToString`** — ещё один виртуальный метод из `object`. По умолчанию он возвращает имя типа, например `Money`. Чтобы при выводе было видно содержимое, его переопределяют:

```csharp
public override string ToString() => $"{Amount} {Currency}";  // 100 RUB
```

Интерполяция `$"{money}"` и `Console.WriteLine(money)` вызывают `ToString` сами.

Писать всё это вручную долго, и легко ошибиться. Для типов, которые сравниваются по данным, в C# есть **record**: компилятор сам пишет `Equals`, `GetHashCode`, `==` и `ToString`. Это следующая тема.

```quiz
id: struct-eq-operator
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var a = new Point(1, 2);
  var b = new Point(1, 2);
  Console.WriteLine(a.Equals(b));
  Console.WriteLine(a == b);

  struct Point(int x, int y)
  {
      public int X { get; } = x;
      public int Y { get; } = y;
  }
answer: [4, 6]
explain: |
  У структуры `Equals` по умолчанию есть и сравнивает поля, а оператор `==` не определён. Его нужно перегрузить самому.
```

```quiz
id: tostring-default
type: output
prompt: Что выведет код?
code: |
  var money = new Money { Amount = 100 };
  Console.WriteLine($"Итого: {money}");

  class Money
  {
      public decimal Amount { get; init; }
      public override string ToString() => $"{Amount} RUB";
  }
answer: "Итого: 100 RUB"
explain: |
  Интерполяция вызывает `ToString`, а он переопределён.
variants:
  - code: |
      var money = new Money { Amount = 100 };
      Console.WriteLine($"Итого: {money}");

      class Money
      {
          public decimal Amount { get; init; }
      }
    answer: "Итого: Money"
    explain: |
      Без переопределения `ToString` возвращает имя типа. Для класса в файле без пространства имён это просто `Money`.
```

:::level middle

**Почему `ValueType.Equals` медленный.** Метод не знает полей конкретной структуры. Если в структуре только простые поля без ссылок и без «дырок» выравнивания, он сравнивает память побайтно. Иначе — получает поля через рефлексию и сравнивает их по одному, упаковывая значения. Плюс сам аргумент `Equals(object)` — упакованная структура. Реализация `IEquatable<T>` убирает и то и другое; `Dictionary` и `HashSet` вызывают её через `EqualityComparer<T>.Default` без упаковки.

**`IEqualityComparer<T>`** — сравнение «снаружи» типа. Его передают в коллекцию, когда сравнивать нужно не так, как задумал тип: `new HashSet<string>(StringComparer.OrdinalIgnoreCase)` считает «Кот» и «кот» одинаковыми.

**Равенство и наследование.** Если наследник добавляет поля, `Equals` базового класса их не видит, и легко получить несимметричное сравнение: `a.Equals(b)` — `true`, а `b.Equals(a)` — `false`. Поэтому типы со своим равенством обычно делают `sealed` или сравнивают и точный тип: `GetType() == other.GetType()`. Record так и делает.

```quiz
id: comparer-ignore-case
type: output
level: middle
prompt: Что выведет код?
code: |
  var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  set.Add("Кот");
  set.Add("кот");
  set.Add("КОТ");
  Console.WriteLine(set.Count);
answer: "1"
explain: |
  Сравнитель без учёта регистра считает все три строки одинаковыми, и для них же даёт одинаковый хеш.
```

:::

::::

::::practice

```quiz
id: money-equality-task
type: code
lang: csharp
prompt: |
  Допишите сравнение по значению для класса `Money`: объекты равны, если совпадают и сумма, и валюта. Реализуйте `Equals(Money?)`, `Equals(object?)` и `GetHashCode`.
starter: |
  public class Money : IEquatable<Money>
  {
      public decimal Amount { get; }
      public string Currency { get; }

      public Money(decimal amount, string currency)
      {
          Amount = amount;
          Currency = currency;
      }

      public bool Equals(Money? other)
      {
      }

      public override bool Equals(object? obj)
      {
      }

      public override int GetHashCode()
      {
      }
  }
tests: |
  var a = new Money(100m, "RUB");
  var b = new Money(100m, "RUB");
  Assert.True(a.Equals(b));
  Assert.True(a.Equals((object)b));
  Assert.Equal(a.GetHashCode(), b.GetHashCode());
  Assert.False(a.Equals(new Money(100m, "USD")));
  Assert.False(a.Equals(new Money(50m, "RUB")));
  Assert.False(a.Equals(null));
  Assert.False(a.Equals("100 RUB"));
  Assert.Equal(1, new HashSet<Money> { a, b }.Count);
solution: |
  public class Money : IEquatable<Money>
  {
      public decimal Amount { get; }
      public string Currency { get; }

      public Money(decimal amount, string currency)
      {
          Amount = amount;
          Currency = currency;
      }

      public bool Equals(Money? other) =>
          other is not null && Amount == other.Amount && Currency == other.Currency;

      public override bool Equals(object? obj) => Equals(obj as Money);

      public override int GetHashCode() => HashCode.Combine(Amount, Currency);
  }
explain: |
  `Equals(object?)` сводится к типизированному: `as` даёт `null` для чужого типа. Хеш строится из тех же полей, что и сравнение, поэтому у равных объектов он одинаковый, и `HashSet` хранит один элемент.
variants:
  - prompt: |
      Допишите сравнение по значению для класса `Coordinate`: объекты равны, если совпадают широта и долгота. Реализуйте `Equals(Coordinate?)`, `Equals(object?)` и `GetHashCode`.
    starter: |
      public class Coordinate : IEquatable<Coordinate>
      {
          public double Lat { get; }
          public double Lon { get; }

          public Coordinate(double lat, double lon)
          {
              Lat = lat;
              Lon = lon;
          }

          public bool Equals(Coordinate? other)
          {
          }

          public override bool Equals(object? obj)
          {
          }

          public override int GetHashCode()
          {
          }
      }
    tests: |
      var a = new Coordinate(55.75, 37.62);
      var b = new Coordinate(55.75, 37.62);
      Assert.True(a.Equals(b));
      Assert.True(a.Equals((object)b));
      Assert.Equal(a.GetHashCode(), b.GetHashCode());
      Assert.False(a.Equals(new Coordinate(55.75, 0)));
      Assert.False(a.Equals(null));
      Assert.Equal(1, new HashSet<Coordinate> { a, b }.Count);
    solution: |
      public class Coordinate : IEquatable<Coordinate>
      {
          public double Lat { get; }
          public double Lon { get; }

          public Coordinate(double lat, double lon)
          {
              Lat = lat;
              Lon = lon;
          }

          public bool Equals(Coordinate? other) =>
              other is not null && Lat == other.Lat && Lon == other.Lon;

          public override bool Equals(object? obj) => Equals(obj as Coordinate);

          public override int GetHashCode() => HashCode.Combine(Lat, Lon);
      }
    explain: |
      Сравнение и хеш опираются на одни и те же поля, поэтому равные координаты дают одинаковый хеш, и множество хранит одну.
```

```quiz
id: reference-equals-fill
type: fill
prompt: Вставьте вызов, который проверяет, что `a` и `b` — один и тот же объект, даже если в классе переопределены `Equals` и `==`.
code: |
  bool same = ___(a, b);
answer: ["ReferenceEquals", "object.ReferenceEquals", "Object.ReferenceEquals"]
explain: |
  `ReferenceEquals` нельзя переопределить: он всегда сравнивает ссылки.
```

::::

::::traps

- **`==` у класса сравнивает ссылки**, даже если `Equals` переопределён. Оператор перегружают отдельно, вместе с `!=`.
- **`==` выбирается по типу переменной:** две одинаковые строки в переменных `object` сравниваются по ссылке.
- **Переопределили `Equals` — переопределите `GetHashCode`**, иначе `HashSet` и `Dictionary` будут ошибаться.
- **У структуры нет `==` по умолчанию**, а её стандартный `Equals` медленный.
- **Изменяемое поле в хеше:** изменили поле объекта внутри `HashSet` — коллекция его потеряет.
- **`ToString` по умолчанию возвращает имя типа**, а не содержимое.

::::

::::summary

```quiz
id: equality-recall
type: recall
prompt: Чем отличаются == и Equals для классов, структур и строк? Каков контракт GetHashCode и как правильно реализовать равенство по значению?
answer: |
  **Класс**: `==` и `Equals` по умолчанию сравнивают ссылки. **Структура**: `Equals` сравнивает поля (медленно, через рефлексию и упаковку), `==` не определён. **`string`**: оба сравнивают текст.
  `==` выбирается при компиляции по типу переменных, `Equals` — виртуальный, по типу объекта. Поэтому строки в переменных `object` через `==` сравниваются по ссылке. `ReferenceEquals` всегда сравнивает ссылки.
  **Контракт `GetHashCode`**: равные по `Equals` объекты обязаны иметь одинаковый хеш; совпадение хешей у разных допустимо; хеш не меняется, пока объект в хеш-таблице.
  **Реализация**: `IEquatable<T>.Equals(T?)` со сравнением полей и проверкой на `null`, `Equals(object?)` через `as`, `GetHashCode` через `HashCode.Combine` по тем же полям. При необходимости — операторы `==` и `!=` через `Equals(left, right)`, и `ToString` для вывода. Для таких типов удобнее `record`.
```

::::

::::test

```quiz
id: test-class-eq-ref
type: choice
part: "Два вида равенства"
prompt: Что сравнивает оператор == для двух объектов класса без перегрузки операторов?
options:
  - "Ссылки: один ли это объект"
  - "Значения всех полей"
  - "Значения публичных свойств"
  - "Хеш-коды"
answer: 0
explain: |
  Для классов по умолчанию равенство ссылочное. Сравнение по значению нужно писать самому или использовать `record`.
```

```quiz
id: test-struct-equals-default
type: output
part: "Два вида равенства"
prompt: Что выведет код?
code: |
  var a = new Size { W = 3, H = 4 };
  var b = new Size { W = 3, H = 4 };
  Console.WriteLine(a.Equals(b));

  struct Size
  {
      public int W;
      public int H;
  }
answer: "True"
explain: |
  Стандартный `Equals` у структуры сравнивает значения всех полей.
```

```quiz
id: test-reference-equals-string
type: output
part: "Два вида равенства"
prompt: Что выведет код?
code: |
  string a = "ок";
  string b = new string(new[] { 'о', 'к' });
  Console.WriteLine(a == b);
  Console.WriteLine(ReferenceEquals(a, b));
answer: |
  True
  False
explain: |
  `==` для строк сравнивает текст, а `ReferenceEquals` — ссылки: строка `b` создана отдельно.
```

```quiz
id: test-object-compare-advice
type: choice
part: "Два вида равенства"
prompt: Как надёжно сравнить по значению два объекта, тип которых известен только как object?
options:
  - "Через Equals: он виртуальный и вызовет сравнение настоящего типа"
  - "Через ==: он всегда сравнивает значения"
  - "Через ReferenceEquals"
  - "Сравнить их GetHashCode"
answer: 0
explain: |
  `==` для `object` сравнит ссылки. Равные хеши не гарантируют равенства.
```

```quiz
id: test-hash-collision
type: choice
part: "Переопределение Equals и GetHashCode"
prompt: Два разных, не равных объекта вернули одинаковый хеш-код. Это ошибка?
options:
  - "Нет, это допустимая коллизия, хеш-таблица потом сравнит объекты через Equals"
  - "Да, хеш-коды разных объектов обязаны различаться"
  - "Да, программа упадёт при добавлении в Dictionary"
  - "Нет, потому что GetHashCode никто не вызывает"
answer: 0
explain: |
  Хеш — число ограниченного размера, и совпадения неизбежны. Частые коллизии лишь замедляют таблицу.
```

```quiz
id: test-only-equals
type: choice
part: "Переопределение Equals и GetHashCode"
prompt: Что будет, если переопределить Equals, но не GetHashCode, и класть объекты в HashSet?
options:
  - "Равные объекты могут оказаться в множестве несколько раз: у них разные хеши от object"
  - "Ошибка компиляции"
  - "HashSet будет работать правильно, хеш ему не нужен"
  - "Исключение при добавлении"
answer: 0
explain: |
  Компилятор только предупреждает. А множество ищет по хешу и до `Equals` не доходит.
```

```quiz
id: test-hash-mutable
type: output
part: "Переопределение Equals и GetHashCode"
prompt: |
  Что выведет код? `HashSet.Contains` ищет элемент по хешу, затем сравнивает через `Equals`.
code: |
  var tag = new Tag { Name = "cs" };
  var set = new HashSet<Tag> { tag };
  tag.Name = "net";
  Console.WriteLine(set.Contains(tag));

  class Tag
  {
      public string Name { get; set; } = "";
      public override bool Equals(object? obj) => obj is Tag t && t.Name == Name;
      public override int GetHashCode() => Name.GetHashCode();
  }
answer: "False"
explain: |
  Объект положен в множество с хешем от `"cs"`. После смены имени хеш другой, и множество ищет не там, где лежит объект. Поэтому в хеш берут неизменяемые поля.
```

```quiz
id: test-equals-object-as
type: choice
part: "Переопределение Equals и GetHashCode"
prompt: |
  Зачем в `Equals(object? obj)` пишут `Equals(obj as Money)`?
options:
  - "as вернёт null для объекта другого типа, и типизированный Equals вернёт false без исключения"
  - "Чтобы упаковать obj"
  - "Без as код не скомпилируется ни при каких условиях"
  - "as проверяет, что obj не равен самому себе"
answer: 0
explain: |
  Приведение `(Money)obj` бросило бы исключение для строки или числа, а `as` просто даёт `null`.
```

```quiz
id: test-eq-operator-separate
type: output
part: "Оператор == и ToString"
prompt: Что выведет код?
code: |
  var a = new Id(5);
  var b = new Id(5);
  Console.WriteLine(a.Equals(b));
  Console.WriteLine(a == b);

  class Id(int value)
  {
      public int Value { get; } = value;
      public override bool Equals(object? obj) => obj is Id other && other.Value == Value;
      public override int GetHashCode() => Value;
  }
answer: |
  True
  False
explain: |
  Переопределённый `Equals` сравнивает значения, но оператор `==` у класса не перегружен и по-прежнему сравнивает ссылки.
```

```quiz
id: test-struct-equatable-why
type: choice
part: "Оператор == и ToString"
prompt: Зачем структуре реализовывать IEquatable<T>, если стандартный Equals уже сравнивает поля?
options:
  - "Стандартный Equals медленный: в общем случае использует рефлексию и упаковку"
  - "Без IEquatable<T> структуры нельзя сравнивать"
  - "Чтобы структура стала ссылочным типом"
  - "Чтобы появился конструктор без параметров"
answer: 0
explain: |
  Своя реализация сравнивает поля напрямую и без упаковки — это важно для структур в коллекциях.
```

```quiz
id: test-tostring-default-name
type: choice
part: "Оператор == и ToString"
prompt: Что возвращает ToString объекта класса, если метод не переопределён?
options:
  - "Полное имя типа"
  - "Значения всех свойств"
  - "Адрес объекта в памяти"
  - "Пустую строку"
answer: 0
explain: |
  Например, `MyApp.Money`. Чтобы видеть содержимое, `ToString` переопределяют.
```

```quiz
id: test-value-type-equals-slow
type: choice
part: "Оператор == и ToString"
level: middle
prompt: Как Dictionary сравнивает ключи-структуры без упаковки?
options:
  - "Через EqualityComparer<T>.Default, который вызывает IEquatable<T>.Equals, если тип его реализует"
  - "Всегда через Equals(object)"
  - "Через ReferenceEquals"
  - "Сравнивает только хеш-коды"
answer: 0
explain: |
  Если `IEquatable<T>` нет, остаётся `Equals(object)` с упаковкой ключа при каждом сравнении.
```

::::
