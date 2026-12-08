---
id: csharp.modern.patterns
title: Pattern matching и switch-выражения
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 1
requires: [csharp.oop.records, csharp.oop.tuples]
quickCheck: [is-declaration, switch-order, property-pattern, relational-and]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-switch
type: output
prompt: Что выведет код?
code: |
  int code = 404;
  string text = code switch
  {
      200 => "OK",
      404 => "Не найдено",
      _ => "Другое"
  };
  Console.WriteLine(text);
answer: "Не найдено"
explain: |
  `switch`-выражение сравнивает значение с каждой веткой сверху вниз и возвращает результат первой подходящей. `_` подходит ко всему остальному.
variants:
  - code: |
      int code = 500;
      string text = code switch
      {
          200 => "OK",
          404 => "Не найдено",
          _ => "Другое"
      };
      Console.WriteLine(text);
    answer: "Другое"
```

::::

::::part Паттерны в is и switch

### Зачем это нужно

Часто код должен по-разному обработать значение в зависимости от того, **какое** оно: какого типа, в каком диапазоне, какие у него поля. Раньше это писали цепочкой проверок и приведений:

```csharp
object value = 42;
if (value is int)
{
    int number = (int)value;  // проверили тип и ещё раз привели
    Console.WriteLine(number * 2);
}
```

Тип проверяется дважды: в `is` и в приведении. **Сопоставление с образцом** (pattern matching) делает это одним шагом. **Образец** (паттерн) — это описание того, каким должно быть значение. Если значение подходит, C# сразу кладёт его в переменную нужного типа.

### Паттерн типа с объявлением

```csharp
object value = 42;
if (value is int number)            // проверка типа и переменная в одном
    Console.WriteLine(number * 2);  // 84
```

Читается так: «если `value` — это `int`, назови его `number`». Переменная `number` существует только там, где проверка точно прошла.

Аналогия: охранник на входе смотрит пропуск. Если пропуск подходит, он сразу пишет ваше имя в журнал. Не нужно проверять пропуск второй раз.

### Константы, null и not

Образцом может быть константа: число, строка, `null`.

```csharp
string? name = null;
if (name is null)
    Console.WriteLine("нет имени");

if (name is not null)
    Console.WriteLine(name.Length);
```

`is null` проверяет именно на `null`, даже если в классе перегружен оператор `==`. Поэтому так проверяют и в современном коде.

### Сравнения и логика: >, <, and, or

С C# 9 в образце можно сравнивать: `>`, `<`, `>=`, `<=`. Такие паттерны называют **реляционными**. Их можно соединять словами `and`, `or`, `not`.

```csharp
int age = 15;
if (age is >= 13 and <= 19)
    Console.WriteLine("подросток");

char c = 'x';
if (c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z'))
    Console.WriteLine("латинская буква");
```

Важно: `and`, `or`, `not` работают **внутри образца**, а `&&`, `||`, `!` — между обычными логическими выражениями. Запись `age is >= 13 and <= 19` проверяет одно значение `age` против двух условий.

```quiz
id: is-declaration
type: output
prompt: Что выведет код?
code: |
  object[] items = { 5, "пять", 2.5, 7 };
  int sum = 0;
  foreach (var item in items)
  {
      if (item is int n)
          sum += n;
  }
  Console.WriteLine(sum);
answer: "12"
explain: |
  Паттерн `is int n` подходит только к целым числам: 5 и 7. Строка и `double` не проходят проверку, и в сумму не попадают.
variants:
  - code: |
      object[] items = { "a", "bc", 3, "def" };
      int total = 0;
      foreach (var item in items)
      {
          if (item is string s)
              total += s.Length;
      }
      Console.WriteLine(total);
    answer: "6"
    explain: |
      `is string s` подходит к трём строкам: их длины 1 + 2 + 3 = 6. Число 3 не строка, его пропускаем.
```

```quiz
id: relational-and
type: choice
prompt: Какое условие верно для чисел от 1 до 9 включительно и только для них?
options:
  - "`x is >= 1 and <= 9`"
  - "`x is >= 1 or <= 9`"
  - "`x is > 1 and < 9`"
  - "`x is not (< 1 and > 9)`"
answer: 0
explain: |
  `and` требует, чтобы выполнялись оба условия. С `or` подошло бы любое число: каждое число либо не меньше 1, либо не больше 9. Строгие `>` и `<` не включают границы. Условие `< 1 and > 9` никогда не выполняется, поэтому `not (...)` верно для всех чисел.
variants:
  - prompt: Какое условие верно для символа, который НЕ является цифрой?
    options:
      - "`c is not (>= '0' and <= '9')`"
      - "`c is not >= '0' and <= '9'`"
      - "`c is >= '0' or <= '9'`"
      - "`c is not '0' or '9'`"
    answer: 0
    explain: |
      Скобки делают так, что `not` отрицает весь диапазон. Без скобок `not` относится только к `>= '0'`: выйдет «меньше '0' и не больше '9'». Условие с `or` верно для любого символа. `not '0' or '9'` значит «не '0' или ровно '9'» — сюда попадут и буквы.
```

::::

::::part switch-выражения

### Проблема старого switch

Обычная инструкция `switch` громоздкая: на каждую ветку `case`, `break`, отдельное присваивание.

```csharp
string text;
switch (code)
{
    case 200:
        text = "OK";
        break;
    case 404:
        text = "Не найдено";
        break;
    default:
        text = "Другое";
        break;
}
```

Чаще всего нам нужно просто **получить значение** по входу. Для этого есть **switch-выражение** (C# 8):

```csharp
string text = code switch
{
    200 => "OK",
    404 => "Не найдено",
    _ => "Другое"
};
```

Разберём по шагам:

1. Сначала пишется проверяемое значение, потом слово `switch`.
2. Каждая ветка — это `образец => результат`. Ветки разделяются запятыми.
3. `_` — **отбрасывание** (discard): образец, который подходит ко всему.
4. Всё выражение возвращает результат первой подходящей ветки.

### Порядок веток важен

Ветки проверяются **сверху вниз**, срабатывает первая подходящая. Поэтому частные случаи пишут выше общих.

```csharp
string Grade(int score) => score switch
{
    >= 90 => "отлично",
    >= 70 => "хорошо",
    >= 50 => "удовлетворительно",
    _ => "плохо"
};
```

Для 95 подходят все три первые ветки, но сработает первая. А если поставить `>= 50` первым, ветки `>= 90` и `>= 70` уже никогда не сработают. Компилятор это видит и выдаёт ошибку: ветка полностью покрыта ветками выше.

Когда ветки только **пересекаются**, компилятор молчит, и порядок решает результат. Например, заказ может быть и большим, и от VIP-клиента:

```csharp
int Discount(Order o) => o switch
{
    { IsVip: true } => 20,  // VIP получает 20, даже с большой суммой
    { Total: >= 1000 } => 10,
    _ => 0
};
```

### Если ни одна ветка не подошла

switch-выражение обязано вернуть значение. Если ни одна ветка не подошла, во время работы программы будет исключение `SwitchExpressionException`. Компилятор предупреждает, когда видит, что не все значения покрыты. Поэтому почти всегда последней веткой пишут `_`.

### Условие when

Если образца мало, к ветке можно добавить условие `when`:

```csharp
string Describe(int x) => x switch
{
    0 => "ноль",
    var n when n % 2 == 0 => "чётное",
    _ => "нечётное"
};
```

`var n` подходит к любому значению и даёт ему имя. А `when` добавляет любое логическое условие.

### Паттерн типа в switch

```csharp
string Describe(object o) => o switch
{
    null => "пусто",
    int i => $"число {i}",
    string s => $"строка длиной {s.Length}",
    _ => "что-то другое"
};
```

Так заменяют длинные цепочки `if (o is int) ... else if (o is string) ...`.

```quiz
id: switch-order
type: output
prompt: Что выведет код?
code: |
  var order = new Order(Total: 5000, IsVip: true);
  Console.WriteLine(Discount(order));

  static int Discount(Order o) => o switch
  {
      { Total: >= 1000 } => 10,
      { IsVip: true } => 20,
      _ => 0
  };

  record Order(decimal Total, bool IsVip);
answer: "10"
explain: |
  Ветки проверяются сверху вниз. Заказ подходит под обе первые ветки, но сработает первая: 10. Чтобы VIP-клиент получал 20, его ветку нужно поставить выше.
variants:
  - code: |
      Console.WriteLine(Kind("admin"));

      static string Kind(string login) => login switch
      {
          var s when s.Length < 6 => "короткий",
          "admin" => "администратор",
          _ => "обычный"
      };
    answer: "короткий"
    explain: |
      В «admin» 5 символов, условие первой ветки верно, и она срабатывает. До константы `"admin"` дело не доходит.
```

```quiz
id: switch-no-match
type: choice
prompt: Что произойдёт, если в switch-выражении нет ветки `_`, и значение не подошло ни под одну ветку?
options:
  - "Во время работы программы будет исключение"
  - "Выражение вернёт null"
  - "Выражение вернёт значение по умолчанию для типа результата"
  - "Выполнится последняя ветка"
answer: 0
explain: |
  switch-выражение обязано вернуть значение. Если подходящей ветки нет, бросается `SwitchExpressionException`. Компилятор заранее предупреждает, что покрыты не все значения.
```

```quiz
id: switch-when
type: output
prompt: Что выведет код?
code: |
  foreach (var x in new[] { 0, 4, 7 })
      Console.Write(Kind(x) + " ");

  static string Kind(int x) => x switch
  {
      0 => "ноль",
      var n when n % 2 == 0 => "чёт",
      _ => "нечет"
  };
answer: "ноль чёт нечет"
explain: |
  0 подходит под первую ветку. 4 не равно 0, зато условие `when n % 2 == 0` верно. 7 не подходит ни под одну из первых двух веток и попадает в `_`.
```

::::

::::part Паттерны свойств, кортежей и позиционные

### Паттерн свойств

Часто решение зависит от **полей объекта**. Паттерн свойств проверяет их прямо в образце:

```csharp
var order = new Order(Total: 1500, IsVip: false);

decimal discount = order switch
{
    { IsVip: true } => 0.2m,
    { Total: >= 1000 } => 0.1m,
    _ => 0m
};
Console.WriteLine(discount);  // 0.1: сумма от 1000

record Order(decimal Total, bool IsVip);
```

Запись `{ Total: >= 1000 }` читается так: «объект, у которого свойство `Total` не меньше 1000». Внутри фигурных скобок можно проверять несколько свойств через запятую. Все они должны подойти.

Паттерн свойств не подходит к `null`. Поэтому `{ }` (пустые скобки) означает «любой объект, но не `null`».

Свойства можно проверять вглубь:

```csharp
if (order is { Customer.City: "Москва" })  // свойство свойства
    Console.WriteLine("доставка по городу");
```

### Паттерн кортежа

Когда решение зависит **от двух значений сразу**, их складывают в кортеж и сопоставляют вместе:

```csharp
string Play(string a, string b) => (a, b) switch
{
    ("камень", "ножницы") => "первый",
    ("ножницы", "бумага") => "первый",
    ("бумага", "камень") => "первый",
    var (x, y) when x == y => "ничья",
    _ => "второй"
};
```

Вместо вложенных `if` получается таблица: каждая строка — одна комбинация.

### Позиционный паттерн

Если у типа есть деконструкция (например, у позиционной записи `record`), его можно разбирать по позициям, как кортеж:

```csharp
record Point(int X, int Y);

string Where(Point p) => p switch
{
    (0, 0) => "в начале координат",
    (0, _) => "на оси Y",
    (_, 0) => "на оси X",
    _ => "где-то ещё"
};
```

`(0, _)` — «X равен нулю, Y любой».

```quiz
id: property-pattern
type: output
prompt: Что выведет код?
code: |
  var users = new[]
  {
      new User("Аня", 17, true),
      new User("Борис", 30, false),
      new User("Вера", 25, true)
  };
  foreach (var u in users)
  {
      if (u is { Age: >= 18, Active: true })
          Console.Write(u.Name + " ");
  }

  record User(string Name, int Age, bool Active);
answer: "Вера"
explain: |
  Нужно, чтобы выполнялись оба условия: возраст от 18 и `Active == true`. Аня младше 18, Борис неактивен. Подходит только Вера.
variants:
  - code: |
      var users = new[]
      {
          new User("Аня", 17, true),
          new User("Борис", 30, false),
          new User("Вера", 25, true)
      };
      foreach (var u in users)
      {
          if (u is { Age: < 18 } or { Active: false })
              Console.Write(u.Name + " ");
      }

      record User(string Name, int Age, bool Active);
    answer: "Аня Борис"
    explain: |
      `or` между двумя паттернами свойств: подходит тот, кто младше 18, или неактивен. Это Аня и Борис.
```

```quiz
id: tuple-pattern
type: output
prompt: Что выведет код?
code: |
  Console.WriteLine(Light(true, false));

  static string Light(bool red, bool yellow) => (red, yellow) switch
  {
      (true, true) => "готовьтесь",
      (true, _) => "стоять",
      (false, true) => "внимание",
      _ => "идти"
  };
answer: "стоять"
explain: |
  Кортеж `(true, false)`. Первая ветка требует `yellow == true` — не подходит. Вторая `(true, _)` принимает любой второй элемент, она и срабатывает.
```

:::level middle

### Паттерн списка

С C# 11 можно сопоставлять массивы и списки по элементам:

```csharp
int[] a = { 1, 2, 3, 4 };

string s = a switch
{
    [] => "пусто",
    [var only] => $"один: {only}",
    [var first, .., var last] => $"от {first} до {last}",
};
Console.WriteLine(s);  // от 1 до 4
```

- `[]` — пустая последовательность;
- `[var only]` — ровно один элемент;
- `..` — **срез**: любое количество элементов (в том числе ноль). В образце может быть только один срез.

Срез можно сохранить в переменную: `[var head, .. var tail]` — первый элемент и массив остальных.

```quiz
id: list-pattern
type: output
level: middle
prompt: Что выведет код?
code: |
  Console.WriteLine(Check(new[] { 7 }) + " " + Check(new[] { 1, 5, 9 }) + " " + Check(new int[0]));

  static string Check(int[] a) => a switch
  {
      [] => "пусто",
      [_] => "один",
      [1, ..] => "с единицы",
      _ => "другое"
  };
answer: "один с единицы пусто"
explain: |
  `[_]` — ровно один элемент любого значения. `[1, ..]` — первый элемент равен 1, дальше что угодно. `[]` подходит к пустому массиву.
```

:::

::::

::::practice

```quiz
id: shipping-task
type: code
lang: csharp
prompt: |
  Допишите метод `Cost`, используя switch-выражение с паттернами свойств. Правила стоимости доставки посылки:
  - вес больше 30 кг — ошибка: бросить `ArgumentException`;
  - доставка в тот же город (`SameCity == true`) — 200;
  - вес до 5 кг включительно — 400;
  - иначе — 400 плюс 50 за каждый полный килограмм сверх 5 (вес 7.9 — это 2 полных килограмма сверх 5).
starter: |
  public record Parcel(double Weight, bool SameCity);

  public static class Shipping
  {
      public static int Cost(Parcel p)
      {
      }
  }
tests: |
  Assert.Equal(200, Shipping.Cost(new Parcel(10, true)));
  Assert.Equal(400, Shipping.Cost(new Parcel(5, false)));
  Assert.Equal(400, Shipping.Cost(new Parcel(1.5, false)));
  Assert.Equal(500, Shipping.Cost(new Parcel(7.9, false)));
  Assert.Equal(1650, Shipping.Cost(new Parcel(30, false)));
  Assert.Throws<ArgumentException>(() => Shipping.Cost(new Parcel(31, true)));
solution: |
  public record Parcel(double Weight, bool SameCity);

  public static class Shipping
  {
      public static int Cost(Parcel p) => p switch
      {
          { Weight: > 30 } => throw new ArgumentException("Слишком тяжёлая посылка"),
          { SameCity: true } => 200,
          { Weight: <= 5 } => 400,
          _ => 400 + 50 * (int)(p.Weight - 5)
      };
  }
explain: |
  Порядок веток задаёт приоритет правил: сначала проверка веса на ошибку, потом город, потом лёгкая посылка. `throw` можно писать прямо в ветке switch-выражения. Приведение `(int)` отбрасывает дробную часть — так получаются полные килограммы.
variants:
  - prompt: |
      Допишите метод `Fee`, используя switch-выражение с паттернами свойств. Правила платы за парковку:
      - время меньше 0 минут — бросить `ArgumentException`;
      - электромобиль (`Electric == true`) — 0;
      - до 15 минут включительно — 0;
      - иначе — 100 за каждый начатый час (61 минута — это 2 часа).
    starter: |
      public record Visit(int Minutes, bool Electric);

      public static class Parking
      {
          public static int Fee(Visit v)
          {
          }
      }
    tests: |
      Assert.Equal(0, Parking.Fee(new Visit(500, true)));
      Assert.Equal(0, Parking.Fee(new Visit(15, false)));
      Assert.Equal(100, Parking.Fee(new Visit(16, false)));
      Assert.Equal(100, Parking.Fee(new Visit(60, false)));
      Assert.Equal(200, Parking.Fee(new Visit(61, false)));
      Assert.Throws<ArgumentException>(() => Parking.Fee(new Visit(-1, true)));
    solution: |
      public record Visit(int Minutes, bool Electric);

      public static class Parking
      {
          public static int Fee(Visit v) => v switch
          {
              { Minutes: < 0 } => throw new ArgumentException("Отрицательное время"),
              { Electric: true } => 0,
              { Minutes: <= 15 } => 0,
              _ => 100 * ((v.Minutes + 59) / 60)
          };
      }
    explain: |
      Проверка на ошибку стоит первой, иначе электромобиль с отрицательным временем прошёл бы бесплатно. `(m + 59) / 60` — деление с округлением вверх для целых чисел.
```

```quiz
id: classify-task
type: code
lang: csharp
prompt: |
  Допишите метод `Classify`: он получает `object` и возвращает строку.
  - `null` → `"null"`;
  - `int` меньше 0 → `"отрицательное"`, `int` 0 и больше → `"число"`;
  - пустая строка → `"пустая строка"`, непустая → `"строка"`;
  - массив `int[]` → `"массив из N"`, где N — длина;
  - всё остальное → `"другое"`.
starter: |
  public static class Classifier
  {
      public static string Classify(object? value)
      {
      }
  }
tests: |
  Assert.Equal("null", Classifier.Classify(null));
  Assert.Equal("отрицательное", Classifier.Classify(-3));
  Assert.Equal("число", Classifier.Classify(0));
  Assert.Equal("пустая строка", Classifier.Classify(""));
  Assert.Equal("строка", Classifier.Classify("abc"));
  Assert.Equal("массив из 3", Classifier.Classify(new[] { 1, 2, 3 }));
  Assert.Equal("другое", Classifier.Classify(2.5));
solution: |
  public static class Classifier
  {
      public static string Classify(object? value) => value switch
      {
          null => "null",
          int and < 0 => "отрицательное",
          int => "число",
          "" => "пустая строка",
          string => "строка",
          int[] a => $"массив из {a.Length}",
          _ => "другое"
      };
  }
explain: |
  `int and < 0` — паттерн типа и реляционный паттерн вместе. Частные ветки (`< 0`, `""`) стоят выше общих (`int`, `string`). Для массива нужна переменная `a`, чтобы взять длину.
variants:
  - prompt: |
      Допишите метод `Describe`: он получает `object` и возвращает строку.
      - `null` → `"ничего"`;
      - `bool` → `"да"` для `true` и `"нет"` для `false`;
      - `double` больше 100 → `"большое"`, другой `double` → `"дробь"`;
      - `string` длиной больше 5 → `"длинный текст"`, другая строка → `"текст"`;
      - всё остальное → `"неизвестно"`.
    starter: |
      public static class Describer
      {
          public static string Describe(object? value)
          {
          }
      }
    tests: |
      Assert.Equal("ничего", Describer.Describe(null));
      Assert.Equal("да", Describer.Describe(true));
      Assert.Equal("нет", Describer.Describe(false));
      Assert.Equal("большое", Describer.Describe(100.5));
      Assert.Equal("дробь", Describer.Describe(3.14));
      Assert.Equal("длинный текст", Describer.Describe("абвгдеё"));
      Assert.Equal("текст", Describer.Describe("абв"));
      Assert.Equal("неизвестно", Describer.Describe(42));
    solution: |
      public static class Describer
      {
          public static string Describe(object? value) => value switch
          {
              null => "ничего",
              true => "да",
              false => "нет",
              double and > 100 => "большое",
              double => "дробь",
              string { Length: > 5 } => "длинный текст",
              string => "текст",
              _ => "неизвестно"
          };
      }
    explain: |
      `true` и `false` — константные паттерны, они подходят только к `bool`. `string { Length: > 5 }` — паттерн типа вместе с паттерном свойств. Число 42 — это `int`, а не `double`, поэтому оно попадает в `_`.
```

::::

::::traps

- **Порядок веток важен.** Срабатывает первая подходящая; частные случаи пишите выше общих.
- **Без `_` возможно исключение** `SwitchExpressionException`, если ни одна ветка не подошла.
- **`not` без скобок относится к ближайшему образцу.** `not >= 0 and <= 9` — это не «не цифра».
- **Паттерн свойств `{ }` не подходит к `null`.** `x is { }` — короткая проверка «не null».
- **`is null` надёжнее `== null`:** оператор `==` можно перегрузить, а `is null` всегда проверяет ссылку.
- **Переменная из `is T x`** доступна только там, где проверка точно прошла.

::::

::::summary

```quiz
id: patterns-recall
type: recall
prompt: Какие бывают паттерны в C# и как работает switch-выражение?
answer: |
  **Паттерны:** типа с объявлением (`o is int n`), константы и `null` (`is null`, `is not null`), реляционные (`> 0`, `<= 9`), логические (`and`, `or`, `not`), свойств (`{ Age: >= 18, Active: true }`, вложенные `{ A.B: 1 }`), кортежа (`(a, b) switch`), позиционный (по деконструкции записи), `var x` и отбрасывание `_`.
  **switch-выражение:** `значение switch { образец => результат, ... }` возвращает результат первой подходящей ветки сверху вниз. Частные ветки — выше общих. Условие `when` добавляет любую проверку. Если ни одна ветка не подошла — `SwitchExpressionException`, поэтому в конце обычно `_`. В ветке можно `throw`.
  **Зачем:** одна проверка вместо `is` и приведения; таблица правил вместо цепочки `if`.
  **Middle:** паттерны списков `[]`, `[var x]`, `[first, .., last]`, срез `..` в образце один.
```

::::

::::test

```quiz
id: test-is-cast
type: choice
part: "Паттерны в is и switch"
prompt: Чем `if (o is string s)` лучше, чем `if (o is string) { var s = (string)o; }`?
options:
  - "Тип проверяется один раз, и переменная нужного типа появляется сразу"
  - "Первый вариант работает и для null"
  - "Второй вариант не компилируется"
  - "Первый вариант создаёт копию строки, а второй — нет"
answer: 0
explain: |
  Паттерн типа с объявлением проверяет тип и сразу даёт переменную. Во втором варианте тип проверяется дважды: в `is` и при приведении. К `null` не подходят оба варианта.
```

```quiz
id: test-is-null
type: choice
part: "Паттерны в is и switch"
prompt: Почему `x is null` надёжнее, чем `x == null`?
options:
  - "Оператор == в классе могут перегрузить, а is null всегда проверяет саму ссылку"
  - "x == null не компилируется для ссылочных типов"
  - "is null работает быстрее в десять раз"
  - "x == null бросает исключение, если x равен null"
answer: 0
explain: |
  Перегруженный `==` может работать неожиданно. `is null` компилятор всегда превращает в прямую проверку ссылки.
```

```quiz
id: test-relational
type: output
part: "Паттерны в is и switch"
prompt: Что выведет код?
code: |
  int[] temps = { -5, 0, 12, 25, 31 };
  foreach (var t in temps)
      if (t is > 0 and < 30)
          Console.Write(t + " ");
answer: "12 25"
explain: |
  Подходят числа строго больше 0 и строго меньше 30: это 12 и 25. Ноль и 31 не входят из-за строгих сравнений.
variants:
  - code: |
      int[] temps = { -5, 0, 12, 25, 31 };
      foreach (var t in temps)
          if (t is <= 0 or >= 30)
              Console.Write(t + " ");
    answer: "-5 0 31"
    explain: |
      `or` пропускает числа, которые не больше 0 или не меньше 30: это -5, 0 и 31.
```

```quiz
id: test-not-paren
type: multi
part: "Паттерны в is и switch"
prompt: Какие условия верны для символа `'7'`?
options:
  - "`c is >= '0' and <= '9'`"
  - "`c is not (>= 'a' and <= 'z')`"
  - "`c is 'a' or 'b'`"
  - "`c is not >= '0'`"
answer: [0, 1]
explain: |
  `'7'` — цифра, поэтому первое условие верно. Это не строчная латинская буква, поэтому верно и `not (...)`. `'a' or 'b'` — только эти два символа. `not >= '0'` значит «меньше '0'», а `'7'` больше.
```

```quiz
id: test-switch-syntax
type: find-bug
part: "switch-выражения"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  static string Day(int d) => d switch
  {
      6 => "суббота",
      7 => "воскресенье";
      _ => "будний"
  };
answer: 4
explain: |
  Ветки switch-выражения разделяются запятыми, а не точкой с запятой. После `"воскресенье"` нужна запятая.
```

```quiz
id: test-switch-order
type: output
part: "switch-выражения"
prompt: Что выведет код?
code: |
  Console.WriteLine(Ticket(70));

  static string Ticket(int age) => age switch
  {
      < 7 => "бесплатно",
      < 18 => "детский",
      >= 65 => "пенсионный",
      _ => "взрослый"
  };
answer: "пенсионный"
explain: |
  70 не меньше 7 и не меньше 18. Следующая ветка `>= 65` подходит.
variants:
  - code: |
      Console.WriteLine(Ticket(40));

      static string Ticket(int age) => age switch
      {
          < 7 => "бесплатно",
          < 18 => "детский",
          >= 65 => "пенсионный",
          _ => "взрослый"
      };
    answer: "взрослый"
    explain: |
      40 не подходит ни под одну из первых трёх веток и попадает в `_`.
```

```quiz
id: test-switch-exception
type: choice
part: "switch-выражения"
prompt: "В switch-выражении над int есть ветки `> 0 => \"плюс\"` и `< 0 => \"минус\"`, больше веток нет. Что будет для 0?"
options:
  - "Исключение SwitchExpressionException"
  - "Пустая строка"
  - "null"
  - "Ошибка компиляции, программа не запустится"
answer: 0
explain: |
  Ноль не подходит ни под одну ветку. Компилятор только предупреждает, что покрыты не все значения, а во время работы бросается `SwitchExpressionException`.
```

```quiz
id: test-when
type: output
part: "switch-выражения"
prompt: Что выведет код?
code: |
  foreach (var w in new[] { "", "да", "привет" })
      Console.Write(Len(w) + ";");

  static string Len(string s) => s switch
  {
      "" => "пусто",
      var x when x.Length < 3 => "коротко",
      _ => "длинно"
  };
answer: "пусто;коротко;длинно;"
explain: |
  Пустая строка подходит под константу `""`. В «да» 2 символа, условие `when` верно. «привет» попадает в `_`.
```

```quiz
id: test-type-switch
type: output
part: "switch-выражения"
prompt: Что выведет код?
code: |
  object[] all = { 3, "три", 3.0, null! };
  foreach (var o in all)
      Console.Write(Name(o) + " ");

  static string Name(object? o) => o switch
  {
      int => "int",
      string => "string",
      null => "null",
      _ => "?"
  };
answer: "int string ? null"
explain: |
  `3.0` — это `double`, для него нет своей ветки, поэтому он попадает в `_`. `null` подходит под ветку `null`.
```

```quiz
id: test-property
type: output
part: "Паттерны свойств, кортежей и позиционные"
prompt: Что выведет код?
code: |
  var p = new Product("Чай", 0, 120m);
  Console.WriteLine(Status(p));

  static string Status(Product p) => p switch
  {
      { Stock: 0 } => "нет в наличии",
      { Price: > 100 } => "дорого",
      _ => "в наличии"
  };

  record Product(string Name, int Stock, decimal Price);
answer: "нет в наличии"
explain: |
  Ветки проверяются сверху вниз. `Stock` равен 0, первая ветка подходит, хотя цена тоже больше 100.
variants:
  - code: |
      var p = new Product("Чай", 5, 120m);
      Console.WriteLine(Status(p));

      static string Status(Product p) => p switch
      {
          { Stock: 0 } => "нет в наличии",
          { Price: > 100 } => "дорого",
          _ => "в наличии"
      };

      record Product(string Name, int Stock, decimal Price);
    answer: "дорого"
    explain: |
      Товар есть на складе, первая ветка не подходит. Цена больше 100 — срабатывает вторая.
```

```quiz
id: test-empty-braces
type: choice
part: "Паттерны свойств, кортежей и позиционные"
prompt: Что проверяет условие `x is { }`?
options:
  - "Что x не равен null"
  - "Что у x нет свойств"
  - "Что x — пустая коллекция"
  - "Что x — объект типа object"
answer: 0
explain: |
  Паттерн свойств без свойств подходит к любому объекту, но не к `null`. Это короткая запись проверки на `null`.
```

```quiz
id: test-tuple
type: output
part: "Паттерны свойств, кортежей и позиционные"
prompt: Что выведет код?
code: |
  Console.WriteLine(Access("admin", false) + " " + Access("user", true));

  static string Access(string role, bool owner) => (role, owner) switch
  {
      ("admin", _) => "всё",
      (_, true) => "своё",
      _ => "ничего"
  };
answer: "всё своё"
explain: |
  Для администратора второй элемент не важен — срабатывает первая ветка. Обычный пользователь-владелец подходит под `(_, true)`.
```

```quiz
id: test-positional
type: output
part: "Паттерны свойств, кортежей и позиционные"
prompt: Что выведет код?
code: |
  Console.WriteLine(Where(new Point(0, 5)));

  static string Where(Point p) => p switch
  {
      (0, 0) => "центр",
      (_, 0) => "ось X",
      (0, _) => "ось Y",
      _ => "плоскость"
  };

  record Point(int X, int Y);
answer: "ось Y"
explain: |
  Позиционная запись разбирается на `X` и `Y`. `(0, 5)`: не центр, Y не ноль — это не ось X. `(0, _)` подходит.
```

```quiz
id: test-list-pattern
type: output
part: "Паттерны свойств, кортежей и позиционные"
level: middle
prompt: Что выведет код?
code: |
  int[] a = { 4, 8, 15, 16 };
  if (a is [var first, .., var last])
      Console.WriteLine(first + last);
answer: "20"
explain: |
  `first` — первый элемент (4), `last` — последний (16). Срез `..` забирает всё посередине. 4 + 16 = 20.
```

```quiz
id: test-list-slice
type: choice
part: "Паттерны свойств, кортежей и позиционные"
level: middle
prompt: К каким массивам подходит образец `[_, _, ..]`?
options:
  - "К массивам из двух и более элементов"
  - "Только к массивам ровно из двух элементов"
  - "К любым массивам, включая пустой"
  - "К массивам из трёх и более элементов"
answer: 0
explain: |
  Два `_` требуют два элемента, а срез `..` может быть пустым или длинным. Значит, подходит любой массив длиной от двух.
```

::::
