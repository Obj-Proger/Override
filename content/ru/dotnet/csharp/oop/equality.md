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

В C# есть два вида равенства:

- **ссылочное** — это один и тот же объект в памяти;
- **по значению** — объекты разные, но содержат одинаковые данные.

![Ссылочное равенство и равенство по значению](equality-kinds.svg "a и c — один объект, a и b — два объекта с одинаковыми данными")

Что выберется по умолчанию, зависит от типа:

| Тип | `==` по умолчанию | `Equals` по умолчанию |
|---|---|---|
| Класс | сравнивает ссылки | сравнивает ссылки |
| Структура | не определён: ошибка компиляции | сравнивает все поля |
| `string` | сравнивает содержимое | сравнивает содержимое |
| `int`, `double`, `bool`… | сравнивает значения | сравнивает значения |

`string` — класс, но для него переопределены и `Equals`, и оператор `==`, поэтому строки сравниваются по тексту.

**Проверить именно ссылки** можно всегда, независимо от переопределений: `ReferenceEquals(a, b)`.

Важная деталь: оператор `==` выбирается **при компиляции по типу переменных**, а `Equals` — виртуальный метод и выбирается по настоящему типу объекта.

```csharp
string s1 = "кот";
string s2 = new string(new[] { 'к', 'о', 'т' });
object o1 = s1;
object o2 = s2;

Console.WriteLine(s1 == s2);       // True:  == для string сравнивает текст
Console.WriteLine(o1 == o2);       // False: == для object сравнивает ссылки
Console.WriteLine(o1.Equals(o2));  // True:  Equals виртуальный, сработала версия string
```

Через переменные типа `object` строки сравнились по ссылке, хотя это те же строки. Поэтому значения неизвестного типа сравнивают через `Equals`, а не `==`.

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

Чтобы объекты класса сравнивались по значению, переопределяют **`Equals`** и **`GetHashCode`** — всегда вместе.

```csharp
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

var a = new Money(100, "RUB");
var b = new Money(100, "RUB");
Console.WriteLine(a.Equals(b));  // True
```

- **`Equals(Money? other)`** из интерфейса `IEquatable<Money>` — сравнение с объектом того же типа, без приведения.
- **`Equals(object? obj)`** — переопределение метода `object`. Его вызывают коллекции и код, который не знает тип. `obj as Money` даёт `null` для чужого типа, и сравнение вернёт `false`.
- **`GetHashCode`** — число, по которому хеш-таблицы (`Dictionary`, `HashSet`) быстро находят объект. `HashCode.Combine` смешивает хеши полей.

**Контракт `GetHashCode`**:

1. Если `a.Equals(b)` — то хеш-коды **обязаны совпадать**.
2. Обратное не нужно: у разных объектов хеш может совпасть (коллизия).
3. Пока объект лежит в хеш-таблице, хеш не должен меняться.

Если переопределить только `Equals`, правило 1 нарушится: у равных объектов останутся разные хеши от `object`, и `HashSet` сочтёт их разными. Компилятор об этом предупредит.

Для хеша берут те же поля, что участвуют в `Equals`, и лучше неизменяемые: изменили поле объекта, лежащего в `HashSet`, — хеш стал другим, и коллекция объект больше не найдёт.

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

Переопределённый `Equals` **не меняет** `==`: для класса оператор по-прежнему сравнивает ссылки. Если нужно, чтобы и `==` сравнивал значения, его перегружают — вместе с `!=`:

```csharp
public static bool operator ==(Money? left, Money? right) => Equals(left, right);
public static bool operator !=(Money? left, Money? right) => !Equals(left, right);
```

Статический `object.Equals(left, right)` сам разбирается с `null`: два `null` равны, `null` и объект — нет, иначе вызывается `left.Equals(right)`.

Перегружать `==` стоит для типов-значений по смыслу — денег, координат, идентификаторов. Для сущностей вроде «заказ» или «пользователь» обычно оставляют сравнение ссылок или сравнивают по `Id`.

**Структуры.** Для структур `Equals` уже сравнивает поля, но `==` не определён вовсе — `a == b` не скомпилируется. Стандартный `Equals` структуры к тому же медленный: в общем случае он перебирает поля через рефлексию и упаковывает аргумент. Поэтому у структур, которые сравнивают часто, реализуют `IEquatable<T>` и операторы.

**`ToString`** — ещё один виртуальный метод `object`. По умолчанию возвращает имя типа, например `Money`. Его переопределяют для отладки и вывода:

```csharp
public override string ToString() => $"{Amount} {Currency}";  // 100 RUB
```

Интерполяция `$"{money}"` и `Console.WriteLine(money)` вызывают `ToString` сами.

Писать всё это вручную долго и легко ошибиться. Для типов, которые сравниваются по значению, в C# есть **record** — компилятор генерирует `Equals`, `GetHashCode`, `==` и `ToString` сам (следующая тема).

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
      public override string ToString() => $"{Amount} ₽";
  }
answer: "Итого: 100 ₽"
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
