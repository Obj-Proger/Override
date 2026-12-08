---
id: csharp.modern.reflection
title: Атрибуты и рефлексия
level: junior
tracks: [backend, fullstack]
minutes: 25
order: 5
requires: [csharp.modern.patterns, csharp.generics.basics]
quickCheck: [attr-what, gettype-typeof, reflection-cost, attr-read]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-reflection
type: output
prompt: Что выведет код?
code: |
  object x = new List<int>();
  Console.WriteLine(x.GetType().Name);
answer: "List`1"
explain: |
  `GetType()` возвращает настоящий тип объекта во время работы программы, даже если переменная объявлена как `object`. Обобщённые типы в .NET называются с обратным апострофом и числом параметров: ``List`1``.
variants:
  - code: |
      object x = 3.5;
      Console.WriteLine(x.GetType().Name);
    answer: "Double"
    explain: |
      В переменной `object` лежит упакованный `double`. `GetType()` показывает настоящий тип — `System.Double`, его короткое имя `Double`.
```

::::

::::part Атрибуты

### Метка на коде

Иногда к коду нужно приклеить **дополнительную информацию**, которая не меняет его логику, но нужна кому-то ещё: компилятору, фреймворку, тестам. Например:

- «этот метод устарел, не используйте его»;
- «этот метод — тест, запусти его»;
- «это поле в JSON называется `user_name`».

Для этого в C# есть **атрибуты**. Атрибут пишут в квадратных скобках перед классом, методом, свойством или параметром:

```csharp
[Obsolete("Используйте NewMethod")]
public void OldMethod() { }

[Fact]  // метод-тест для xUnit
public void Sum_Works() { }

public class User
{
    [JsonPropertyName("user_name")]  // имя в JSON
    public string Name { get; set; } = "";
}
```

Аналогия: стикер на коробке. «Хрупкое», «Верх». Содержимое коробки от стикера не меняется, но грузчики, которые читают стикеры, ведут себя по-другому.

### Кто читает атрибуты

Сам по себе атрибут **ничего не делает**. Его читает кто-то другой:

- **компилятор** — например, `[Obsolete]` даёт предупреждение там, где вызывают метод;
- **фреймворк во время работы** — xUnit ищет методы с `[Fact]`, ASP.NET Core читает `[HttpGet]` и `[Authorize]`, сериализатор JSON — `[JsonPropertyName]`;
- **генераторы кода** при сборке.

### Свой атрибут

Атрибут — это обычный класс, наследник `System.Attribute`. По соглашению его имя кончается на `Attribute`, а при использовании это слово можно не писать.

```csharp
[AttributeUsage(AttributeTargets.Property)]  // где можно применять
public class MaxLengthAttribute(int length) : Attribute
{
    public int Length { get; } = length;
}

public class Product
{
    [MaxLength(50)]  // можно писать без слова Attribute
    public string Title { get; set; } = "";
}
```

`[AttributeUsage]` ограничивает, где атрибут разрешён: только на свойствах, только на классах и т. д. Аргументы атрибута должны быть **константами**: числами, строками, `typeof(...)`, значениями `enum`. Вычислять их во время работы нельзя.

```quiz
id: attr-what
type: choice
prompt: Что делает атрибут `[MaxLength(50)]` на свойстве сам по себе?
options:
  - "Ничего: это метаданные, которые прочитает кто-то другой — валидатор, фреймворк, компилятор"
  - "Обрезает строку до 50 символов при присваивании"
  - "Бросает исключение, если строка длиннее 50 символов"
  - "Выделяет под свойство ровно 50 символов памяти"
answer: 0
explain: |
  Атрибут — это информация о коде. Поведение появляется, только если какой-то код прочитает атрибут и что-то с ним сделает.
variants:
  - prompt: Кто реагирует на атрибут `[Obsolete]` у метода?
    options:
      - "Компилятор: он выдаёт предупреждение там, где метод вызывают"
      - "Сам метод: он перестаёт выполняться"
      - "Сборщик мусора: он удаляет метод из памяти"
      - "Операционная система при запуске программы"
    answer: 0
    explain: |
      `[Obsolete]` читает компилятор. Метод работает как раньше, но каждый его вызов подсвечивается предупреждением с текстом из атрибута.
```

```quiz
id: attr-args
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  public class Settings
  {
      [Description("Создано " + DateTime.Now)]
      public string Name { get; set; } = "";
  }

  public class DescriptionAttribute(string text) : Attribute
  {
      public string Text { get; } = text;
  }
answer: 3
explain: |
  Аргументы атрибута должны быть константами, известными при компиляции. `DateTime.Now` вычисляется только во время работы программы.
```

::::

::::part Рефлексия: тип как объект

### Программа, которая смотрит на себя

Обычно код знает типы заранее: мы пишем `user.Name`, и компилятор проверяет, что такое свойство есть. Но иногда типы заранее **неизвестны**:

- сериализатор JSON должен превратить в текст **любой** объект — и ваш `User`, и чужой `Order`;
- xUnit должен найти все методы с `[Fact]` в вашей сборке;
- контейнер зависимостей должен создать объект, посмотрев на параметры его конструктора.

Для этого есть **рефлексия** (reflection, «отражение»): возможность во время работы программы узнать, какие у типа свойства, методы, атрибуты, — и обратиться к ним по имени. Основной класс — `System.Type`.

### Как получить Type

```csharp
Type a = typeof(string);      // по имени типа, известному при компиляции
Type b = "привет".GetType();  // по объекту, во время работы

object o = new List<int>();
Console.WriteLine(o.GetType() == typeof(List<int>));  // True
```

- `typeof(T)` — тип, который вы знаете, когда пишете код;
- `obj.GetType()` — **настоящий** тип объекта во время работы, даже если переменная объявлена как `object` или как базовый класс.

```csharp
Animal pet = new Cat();
Console.WriteLine(pet.GetType().Name);  // Cat, а не Animal
```

### Что можно узнать

```csharp
Type t = typeof(Product);

foreach (var p in t.GetProperties())  // все публичные свойства
    Console.WriteLine($"{p.Name}: {p.PropertyType.Name}");

var title = t.GetProperty("Title");           // одно свойство по имени
var product = new Product { Title = "Чай" };
Console.WriteLine(title!.GetValue(product));  // Чай — значение у объекта

object created = Activator.CreateInstance(t)!;  // создать объект по типу
```

`GetProperties()`, `GetMethods()`, `GetFields()`, `GetConstructors()` возвращают описания членов. Через них можно прочитать и записать значение (`GetValue`, `SetValue`) или вызвать метод (`Invoke`).

### Чтение атрибутов

Атрибуты читаются тоже через рефлексию:

```csharp
foreach (var p in typeof(Product).GetProperties())
{
    var max = p.GetCustomAttribute<MaxLengthAttribute>();  // null, если атрибута нет
    if (max is not null)
        Console.WriteLine($"{p.Name}: до {max.Length} символов");
}
```

Так и устроены валидаторы, сериализаторы и тестовые фреймворки: «пройти по свойствам, посмотреть атрибуты, сделать что-то по правилам».

```quiz
id: gettype-typeof
type: output
prompt: Что выведет код?
code: |
  Shape s = new Circle();
  Console.WriteLine($"{s.GetType().Name} {typeof(Shape).Name} {s.GetType() == typeof(Shape)}");

  class Shape { }
  class Circle : Shape { }
answer: "Circle Shape False"
explain: |
  `GetType()` возвращает настоящий тип объекта — `Circle`. `typeof(Shape)` — тип, указанный в коде. Это разные типы, хотя `Circle` наследует `Shape`.
variants:
  - code: |
      object o = "текст";
      Console.WriteLine($"{o.GetType().Name} {o.GetType() == typeof(string)} {o is object}");
    answer: "String True True"
    explain: |
      В переменной `object` лежит строка, `GetType()` это показывает. Любой объект — это `object`, поэтому `is object` верно.
```

```quiz
id: attr-read
type: output
prompt: Что выведет код?
code: |
  using System.Reflection;

  foreach (var p in typeof(Form).GetProperties())
  {
      var r = p.GetCustomAttribute<RequiredAttribute>();
      Console.Write(r is null ? "" : p.Name + " ");
  }

  public class Form
  {
      [Required] public string Email { get; set; } = "";
      public string Comment { get; set; } = "";
      [Required] public int Age { get; set; }
  }

  [AttributeUsage(AttributeTargets.Property)]
  public class RequiredAttribute : Attribute { }
answer: "Email Age"
explain: |
  `GetCustomAttribute<T>()` возвращает атрибут или `null`, если его нет. Атрибут есть у `Email` и `Age`, у `Comment` его нет. Свойства перечисляются в порядке объявления.
```

```quiz
id: reflection-getvalue
type: output
prompt: Что выведет код?
code: |
  var p = new Point { X = 3, Y = 4 };
  foreach (var prop in typeof(Point).GetProperties())
      Console.Write($"{prop.Name}={prop.GetValue(p)} ");

  public class Point
  {
      public int X { get; set; }
      public int Y { get; set; }
  }
answer: "X=3 Y=4"
explain: |
  Рефлексия перебирает публичные свойства типа, а `GetValue` читает значение у конкретного объекта. Так работают сериализаторы.
```

::::

::::part Цена рефлексии и замены

### Почему рефлексию не пишут каждый день

Рефлексия — мощный инструмент, но у неё есть цена.

**1. Скорость.** Вызов через рефлексию в десятки раз медленнее обычного: каждый раз нужно найти член по имени, проверить типы, упаковать аргументы в `object`. Поэтому библиотеки кэшируют найденные `PropertyInfo` и `MethodInfo`, а то и генерируют код один раз.

**2. Нет проверки компилятором.** Опечатка в `GetProperty("Titel")` не даст ошибки при сборке. Программа вернёт `null` и упадёт во время работы. Переименовали свойство — рефлексия молча сломалась. Отчасти помогает `nameof(Product.Title)`: это имя проверяет компилятор.

**3. Обход инкапсуляции.** Через рефлексию можно прочитать и изменить даже `private`-поле. Это ломает правила класса и делает код хрупким.

**4. Обрезка (trimming) и AOT.** При публикации с обрезкой неиспользуемый код удаляется. Компилятор не видит, что к свойству обращаются по строковому имени, и может его удалить.

### Что выбрать вместо

- **Обычный код, интерфейсы, обобщения** — если типы известны заранее, рефлексия не нужна.
- **Генераторы кода (source generators)** — пишут нужный код при сборке. Так, например, работает быстрый режим `System.Text.Json`: вместо рефлексии при каждом вызове — заранее сгенерированный сериализатор.

Правило: в своём прикладном коде рефлексия нужна редко. Важнее понимать, что её **используют фреймворки**, и поэтому атрибуты на ваших классах что-то значат.

```quiz
id: reflection-cost
type: multi
prompt: Какие недостатки есть у вызова членов через рефлексию?
options:
  - "Он заметно медленнее обычного вызова"
  - "Опечатка в имени члена не ловится при компиляции"
  - "Можно случайно обойти private и сломать инвариант класса"
  - "Рефлексия работает только в Debug-сборке"
answer: [0, 1, 2]
explain: |
  Поиск по имени и упаковка аргументов стоят времени, имя-строку компилятор не проверяет, а доступ к `private` нарушает инкапсуляцию. В Release рефлексия работает так же.
```

```quiz
id: nameof-safe
type: choice
prompt: "Зачем писать `GetProperty(nameof(User.Email))` вместо `GetProperty(\"Email\")`?"
options:
  - "Компилятор проверит имя, и при переименовании свойства код не сломается молча"
  - "nameof работает быстрее строки во время выполнения"
  - "GetProperty не принимает обычные строки"
  - "nameof возвращает PropertyInfo, а не строку"
answer: 0
explain: |
  `nameof` превращается в строку при компиляции, но проверяет, что такое свойство есть. Переименование в IDE поменяет и его.
```

:::level middle

### Ускорение рефлексии

Если без рефлексии не обойтись, её результаты кэшируют: найти `PropertyInfo` один раз и хранить в словаре по типу. Ещё быстрее — один раз собрать делегат: `Delegate.CreateDelegate` или деревья выражений (`Expression.Lambda(...).Compile()`), и дальше вызывать его как обычный метод.

### Обобщения и рефлексия

`typeof(List<>)` — **открытый** обобщённый тип без аргумента. Из него можно сделать закрытый: `typeof(List<>).MakeGenericType(typeof(int))` даёт `List<int>`. Так контейнеры зависимостей регистрируют `IRepository<>` для всех типов сразу.

```quiz
id: open-generic
type: output
level: middle
prompt: Что выведет код?
code: |
  Type open = typeof(Dictionary<,>);
  Type closed = open.MakeGenericType(typeof(string), typeof(int));
  Console.WriteLine($"{open.IsGenericTypeDefinition} {closed == typeof(Dictionary<string, int>)}");
answer: "True True"
explain: |
  `Dictionary<,>` — определение обобщённого типа без аргументов. `MakeGenericType` подставляет аргументы и даёт тот же тип, что `Dictionary<string, int>`.
```

:::

::::

::::practice

```quiz
id: validator-task
type: code
lang: csharp
prompt: |
  Допишите метод `Validate`. Он проходит по публичным свойствам объекта и для каждого свойства-строки с атрибутом `MaxLength` проверяет длину. Верните список имён свойств, где строка длиннее, чем разрешено (`null` считается допустимым). Порядок — как у свойств в классе.
starter: |
  using System.Reflection;

  [AttributeUsage(AttributeTargets.Property)]
  public class MaxLengthAttribute(int length) : Attribute
  {
      public int Length { get; } = length;
  }

  public class Article
  {
      [MaxLength(10)] public string? Title { get; set; }
      [MaxLength(5)] public string? Author { get; set; }
      public string? Body { get; set; }
  }

  public static class Validator
  {
      public static List<string> Validate(object obj)
      {
      }
  }
tests: |
  var bad = new Article { Title = "Очень длинный заголовок", Author = "Аня", Body = "текст" };
  Assert.Equal(new List<string> { "Title" }, Validator.Validate(bad));
  var worse = new Article { Title = "Ок", Author = "Александра Петровна", Body = null };
  Assert.Equal(new List<string> { "Author" }, Validator.Validate(worse));
  var ok = new Article { Title = "Ок", Author = "Аня", Body = new string('x', 1000) };
  Assert.Equal(new List<string>(), Validator.Validate(ok));
solution: |
  using System.Reflection;

  [AttributeUsage(AttributeTargets.Property)]
  public class MaxLengthAttribute(int length) : Attribute
  {
      public int Length { get; } = length;
  }

  public class Article
  {
      [MaxLength(10)] public string? Title { get; set; }
      [MaxLength(5)] public string? Author { get; set; }
      public string? Body { get; set; }
  }

  public static class Validator
  {
      public static List<string> Validate(object obj)
      {
          var errors = new List<string>();
          foreach (var prop in obj.GetType().GetProperties())
          {
              var max = prop.GetCustomAttribute<MaxLengthAttribute>();
              if (max is null)
                  continue;

              if (prop.GetValue(obj) is string s && s.Length > max.Length)
                  errors.Add(prop.Name);
          }
          return errors;
      }
  }
explain: |
  `obj.GetType()` даёт настоящий тип объекта, `GetProperties` — его свойства, `GetCustomAttribute` — атрибут или `null`. Паттерн `is string s` отсекает и `null`, и не-строки. Так в миниатюре работают валидаторы вроде DataAnnotations.
variants:
  - prompt: |
      Допишите метод `Describe`. Он проходит по публичным свойствам объекта и собирает строку вида `"Имя=значение; Имя=значение"`. Свойства с атрибутом `Hidden` пропускаются. Значение `null` выводится как `null`.
    starter: |
      using System.Reflection;

      [AttributeUsage(AttributeTargets.Property)]
      public class HiddenAttribute : Attribute { }

      public class Account
      {
          public string Login { get; set; } = "";
          [Hidden] public string Password { get; set; } = "";
          public int Age { get; set; }
          public string? Note { get; set; }
      }

      public static class Dumper
      {
          public static string Describe(object obj)
          {
          }
      }
    tests: |
      var u = new Account { Login = "anna", Password = "123", Age = 30, Note = null };
      Assert.Equal("Login=anna; Age=30; Note=null", Dumper.Describe(u));
    solution: |
      using System.Reflection;

      [AttributeUsage(AttributeTargets.Property)]
      public class HiddenAttribute : Attribute { }

      public class Account
      {
          public string Login { get; set; } = "";
          [Hidden] public string Password { get; set; } = "";
          public int Age { get; set; }
          public string? Note { get; set; }
      }

      public static class Dumper
      {
          public static string Describe(object obj)
          {
              var parts = new List<string>();
              foreach (var prop in obj.GetType().GetProperties())
              {
                  if (prop.GetCustomAttribute<HiddenAttribute>() is not null)
                      continue;

                  parts.Add($"{prop.Name}={prop.GetValue(obj) ?? "null"}");
              }
              return string.Join("; ", parts);
          }
      }
    explain: |
      Так логгеры и отладочные выводы прячут пароли: свойство помечают атрибутом, а код вывода его пропускает. `?? "null"` подставляет текст вместо пустого значения.
```

::::

::::traps

- **Атрибут сам ничего не делает.** Его читает компилятор, фреймворк или ваш код.
- **Аргументы атрибута — только константы**: числа, строки, `typeof`, `enum`.
- **`GetType()` — настоящий тип объекта**, `typeof(T)` — тип, названный в коде.
- **Рефлексия медленная** — кэшируйте найденные члены.
- **Имена-строки не проверяются компилятором.** Используйте `nameof`.
- **Рефлексия видит `private`**, но лезть туда — значит ломать инкапсуляцию.

::::

::::summary

```quiz
id: reflection-recall
type: recall
prompt: Что такое атрибуты и рефлексия, кто их использует и чем рефлексия опасна?
answer: |
  **Атрибуты:** метаданные в `[ ]` на классах, методах, свойствах, параметрах. Сами ничего не делают — их читают компилятор (`[Obsolete]`), фреймворки во время работы (`[Fact]`, `[HttpGet]`, `[Authorize]`, `[JsonPropertyName]`), генераторы кода. Свой атрибут — наследник `Attribute`, имя на `Attribute`, `[AttributeUsage]` задаёт цели; аргументы — константы.
  **Рефлексия:** работа с типами во время выполнения через `Type`: `typeof(T)` и `obj.GetType()` (настоящий тип). `GetProperties`, `GetMethods`, `GetValue`/`SetValue`, `Invoke`, `Activator.CreateInstance`, `GetCustomAttribute<T>()`. На ней построены сериализаторы, валидаторы, тестовые фреймворки, DI.
  **Цена:** медленно (кэшировать), нет проверки имён компилятором (`nameof`), обход `private`, проблемы с обрезкой и AOT. Замена — обычный код, интерфейсы, обобщения, source generators.
  **Middle:** кэш делегатов (`CreateDelegate`, деревья выражений), открытые обобщённые типы `typeof(List<>)` и `MakeGenericType`.
```

::::

::::test

```quiz
id: test-attr-reader
type: choice
part: "Атрибуты"
prompt: Почему метод с атрибутом `[Fact]` запускается как тест?
options:
  - "Фреймворк xUnit через рефлексию ищет методы с этим атрибутом и вызывает их"
  - "Компилятор превращает такой метод в отдельную программу"
  - "Атрибут сам вызывает метод при запуске сборки"
  - "Так помечаются методы, которые вызывает Main"
answer: 0
explain: |
  Атрибут — только пометка. xUnit загружает сборку с тестами, находит методы с `[Fact]` и вызывает их.
```

```quiz
id: test-attr-name
type: choice
part: "Атрибуты"
prompt: "Класс атрибута называется `AuditAttribute`. Как его можно применить к методу?"
options:
  - "`[Audit]` или `[AuditAttribute]`"
  - "Только `[AuditAttribute]`"
  - "Только `[Audit]`"
  - "`@Audit`"
answer: 0
explain: |
  Суффикс `Attribute` при применении можно опускать. Обе записи означают один и тот же атрибут.
```

```quiz
id: test-attr-usage
type: choice
part: "Атрибуты"
prompt: "Зачем на классе атрибута пишут `[AttributeUsage(AttributeTargets.Method)]`?"
options:
  - "Чтобы атрибут можно было ставить только на методы"
  - "Чтобы атрибут вызывал метод"
  - "Чтобы атрибут стал быстрее"
  - "Чтобы атрибут читался без рефлексии"
answer: 0
explain: |
  `AttributeUsage` задаёт, к чему можно применять атрибут. Попытка поставить его на класс или свойство даст ошибку компиляции.
```

```quiz
id: test-attr-const
type: multi
part: "Атрибуты"
prompt: Что можно передать аргументом атрибута?
options:
  - "Число `42`"
  - "Строку `\"admin\"`"
  - "`typeof(User)`"
  - "`Guid.NewGuid()`"
answer: [0, 1, 2]
explain: |
  Аргументы атрибута записываются в сборку при компиляции, поэтому должны быть константами: числа, строки, `typeof`, значения `enum`. `Guid.NewGuid()` вычисляется во время работы.
```

```quiz
id: test-gettype
type: output
part: "Рефлексия: тип как объект"
prompt: Что выведет код?
code: |
  object[] items = { 1, "a", 2.0, 'c' };
  foreach (var i in items)
      Console.Write(i.GetType().Name + " ");
answer: "Int32 String Double Char"
explain: |
  `GetType()` показывает настоящий тип каждого объекта. Имена — из .NET: `int` это `Int32`, `char` — `Char`.
```

```quiz
id: test-typeof-vs-gettype
type: choice
part: "Рефлексия: тип как объект"
prompt: Чем `typeof(T)` отличается от `obj.GetType()`?
options:
  - "typeof берёт тип, названный в коде; GetType — настоящий тип объекта во время работы"
  - "typeof работает только со строками"
  - "GetType возвращает имя типа строкой, а typeof — объект Type"
  - "Ничем, это синонимы"
answer: 0
explain: |
  `typeof` вычисляется при компиляции по имени типа. `GetType()` вызывается у объекта и может вернуть наследника, если переменная объявлена как базовый тип.
```

```quiz
id: test-getproperty-null
type: output
part: "Рефлексия: тип как объект"
prompt: Что выведет код?
code: |
  var prop = typeof(Item).GetProperty("Nmae");
  Console.WriteLine(prop is null ? "нет" : "есть");

  public class Item
  {
      public string Name { get; set; } = "";
  }
answer: "нет"
explain: |
  Свойства с именем «Nmae» нет — опечатка. Компилятор этого не заметит: `GetProperty` просто вернёт `null`.
```

```quiz
id: test-setvalue
type: output
part: "Рефлексия: тип как объект"
prompt: Что выведет код?
code: |
  var c = new Counter();
  typeof(Counter).GetProperty("Value")!.SetValue(c, 10);
  c.Value++;
  Console.WriteLine(c.Value);

  public class Counter
  {
      public int Value { get; set; }
  }
answer: "11"
explain: |
  `SetValue` записывает 10 в свойство объекта `c`. Дальше обычный код увеличивает его до 11.
```

```quiz
id: test-create-instance
type: choice
part: "Рефлексия: тип как объект"
prompt: Что делает `Activator.CreateInstance(type)`?
options:
  - "Создаёт объект указанного типа, вызывая его конструктор без параметров"
  - "Создаёт новый тип во время работы программы"
  - "Копирует существующий объект"
  - "Возвращает описание конструкторов типа"
answer: 0
explain: |
  Так создают объекты, тип которых известен только во время работы — например, найденные в сборке плагины.
```

```quiz
id: test-cost
type: choice
part: "Цена рефлексии и замены"
prompt: Сериализатор вызывает GetProperties для каждого объекта при каждом сохранении и работает медленно. Что сделать в первую очередь?
options:
  - "Один раз найти свойства для типа и хранить их в кэше"
  - "Перейти на Thread.Sleep между вызовами"
  - "Сделать все свойства private"
  - "Вызывать GetProperties дважды"
answer: 0
explain: |
  Самое дорогое — поиск членов. Найденный список `PropertyInfo` для типа не меняется, его можно кэшировать в словаре.
```

```quiz
id: test-private
type: choice
part: "Цена рефлексии и замены"
prompt: Почему менять private-поля чужого класса через рефлексию — плохая идея?
options:
  - "Это обходит правила класса: можно сломать его инвариант, а при обновлении библиотеки поле могут переименовать"
  - "Рефлексия не умеет работать с private"
  - "Это запрещено компилятором"
  - "Поле сразу становится public"
answer: 0
explain: |
  Закрытые поля — внутреннее устройство класса. Класс не ждёт, что их изменят снаружи, а автор библиотеки может поменять их в любой версии.
```

```quiz
id: test-generators
type: choice
part: "Цена рефлексии и замены"
level: middle
prompt: Чем генератор кода (source generator) лучше рефлексии для сериализации?
options:
  - "Код для типов пишется при сборке: нет поиска по именам во время работы, и обрезка не удалит нужное"
  - "Генератор работает во время выполнения и не требует компиляции"
  - "Генератор умеет читать private-поля, а рефлексия — нет"
  - "Генераторы работают только в Debug"
answer: 0
explain: |
  Генератор анализирует типы при компиляции и создаёт обычный C#-код. Он быстрый, проверяется компилятором и дружит с обрезкой и AOT.
```

```quiz
id: test-make-generic
type: output
part: "Цена рефлексии и замены"
level: middle
prompt: Что выведет код?
code: |
  Type t = typeof(List<>).MakeGenericType(typeof(string));
  var list = (List<string>)Activator.CreateInstance(t)!;
  list.Add("а");
  Console.WriteLine($"{t.IsGenericTypeDefinition} {list.Count}");
answer: "False 1"
explain: |
  После `MakeGenericType` тип закрыт — это `List<string>`, а не определение `List<>`. `Activator` создал пустой список, в него добавили один элемент.
```

::::
