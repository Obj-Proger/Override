---
id: csharp.modern.nullable
title: Nullable reference types на практике
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 2
requires: [csharp.types.null, csharp.oop.records]
quickCheck: [flow-check, ctor-warning, return-empty, throw-if-null]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-nullable
type: output
prompt: Что выведет код?
code: |
  string? city = null;
  Console.WriteLine(city?.Length ?? -1);
  city = "Казань";
  Console.WriteLine(city?.Length ?? -1);
answer: |
  -1
  6
explain: |
  `?.` возвращает `null`, если слева `null`, а `??` подставляет значение справа. Для «Казань» длина 6.
variants:
  - code: |
      string? city = "Омск";
      Console.WriteLine(city?.ToUpper() ?? "нет");
      city = null;
      Console.WriteLine(city?.ToUpper() ?? "нет");
    answer: |
      ОМСК
      нет
    explain: |
      Пока строка есть, `?.` вызывает `ToUpper`. Для `null` вызова нет, и `??` подставляет «нет».
```

::::

::::part Как компилятор следит за null

### Короткое напоминание

С C# 8 ссылочный тип можно пометить знаком `?`. `string` — «здесь всегда строка», `string?` — «здесь может быть `null`». Режим включает строка `<Nullable>enable</Nullable>` в `.csproj`, в новых проектах он включён сразу.

Это только **проверка при компиляции**: компилятор выдаёт предупреждения, а во время работы программы ничего не проверяется. Эта тема — о том, как с этими предупреждениями жить в реальном коде.

### Состояние «может быть null»

Компилятор помнит для каждой переменной одно из двух состояний:

- **«не null»** — можно обращаться к членам без предупреждения;
- **«может быть null»** — обращение `x.Length` даёт предупреждение.

Состояние меняется по ходу кода. Это называют **анализом потока**: компилятор читает код сверху вниз, как человек, и запоминает, что уже проверено.

```csharp
string? name = ReadName();       // может быть null
Console.WriteLine(name.Length);  // предупреждение

if (name is null)
    return;  // дальше name точно не null

Console.WriteLine(name.Length);  // предупреждения нет
```

После `if (name is null) return;` компилятор знает: если мы дошли до следующей строки, `name` не `null`. Такую проверку в начале метода называют **ранним выходом** (guard clause). Код с ранними выходами читается проще вложенных `if`.

### Что компилятор понимает

Состояние «не null» появляется после:

- присваивания значения, которое не `null`: `name = "Анна";`;
- проверок `is null`, `is not null`, `== null`, `!= null`;
- `??`: в `string s = name ?? "";` переменная `s` не `null`;
- паттернов: `if (obj is string s)` — `s` не `null`.

Аналогия: учитель проверил ваш пропуск у двери. Пока вы в классе, повторно не проверяют. Но если вы вышли за дверь (присвоили переменной что-то «может быть null»), проверят снова.

### Предупреждения — это не ошибки

Код с предупреждениями соберётся и запустится. Но предупреждение говорит: «здесь, вероятно, будет `NullReferenceException`». В командах часто включают `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, и тогда сборка не пройдёт, пока все такие места не исправлены.

```quiz
id: flow-check
type: find-bug
prompt: В какой строке компилятор предупредит о возможном разыменовании null?
code: |
  static int Count(string? text)
  {
      if (text is null)
          Console.WriteLine("пусто");
      return text.Length;
  }
answer: 5
explain: |
  После `if` нет раннего выхода: при `text == null` выполнение дойдёт до `text.Length`. Нужен `return 0;` внутри `if`, тогда в строке 5 предупреждения не будет.
variants:
  - code: |
      static string Upper(string? text)
      {
          string result = text ?? "";
          Console.WriteLine(result.Length);
          return text.ToUpper();
      }
    answer: 5
    explain: |
      `result` после `??` точно не `null`, а вот `text` никто не проверял. В строке 5 возможно разыменование `null`.
```

```quiz
id: flow-states
type: multi
prompt: "Переменная объявлена как `string? s`. После каких строк компилятор считает, что `s` не null?"
options:
  - "`if (s is null) return;`"
  - "`s = \"текст\";`"
  - "`s = s ?? \"\";`"
  - "`Console.WriteLine(s);`"
answer: [0, 1, 2]
explain: |
  Ранний выход, присваивание строки и `??` с непустым значением дают состояние «не null». Простой вывод в консоль ничего не проверяет.
```

::::

::::part Свойства и конструкторы

### Предупреждение о непроинициализированном свойстве

Самое частое предупреждение в новом проекте — CS8618:

```csharp
public class User
{
    public string Name { get; set; }  // CS8618: свойство не инициализировано
}
```

Компилятор рассуждает так: `Name` объявлен как «всегда строка». Но после `new User()` в нём будет `null`. Обещание нарушено.

Есть четыре честных способа это исправить. Выбор зависит от смысла свойства.

### 1. Значение по умолчанию

Если у свойства есть разумное начальное значение:

```csharp
public string Name { get; set; } = "";
public List<string> Tags { get; } = new();
```

Особенно это подходит для коллекций: пустой список лучше, чем `null`.

### 2. Конструктор

Если без значения объект не имеет смысла, требуем его в конструкторе:

```csharp
public class User
{
    public User(string name) => Name = name;
    public string Name { get; }
}
```

Или короче — позиционная запись: `record User(string Name);`.

### 3. required

С C# 11 свойство можно пометить словом `required`. Тогда тот, кто создаёт объект, **обязан** задать его в инициализаторе:

```csharp
public class User
{
    public required string Name { get; init; }
}

var ok = new User { Name = "Анна" };  // ок
var bad = new User();                 // ошибка компиляции: Name не задан
```

Это удобно для объектов-данных (DTO), которые создаются с инициализатором.

### 4. Свойство и правда может быть пустым

Если `null` — нормальное значение («отчества может не быть»), так и пишем:

```csharp
public string? MiddleName { get; set; }
```

### Чего не делать

Иногда пишут `public string Name { get; set; } = null!;`. Предупреждение пропадает, но обещание остаётся ложным: после `new User()` там всё равно `null`. Такой приём оправдан, только если значение гарантированно заполнит фреймворк (например, EF Core для навигационных свойств).

```quiz
id: ctor-warning
type: choice
prompt: "Заказ без номера не имеет смысла. Как лучше убрать предупреждение у `public string Number { get; set; }`?"
options:
  - "Принимать номер в конструкторе или сделать свойство required"
  - "Написать `= null!;`"
  - "Сделать тип `string?`"
  - "Отключить nullable в проекте"
answer: 0
explain: |
  Если значение обязательно, объект нельзя создавать без него — это обеспечивает конструктор или `required`. `null!` лишь прячет проблему, а `string?` говорит, что номера может не быть, что неправда.
variants:
  - prompt: "У клиента может не быть телефона. Как правильно объявить свойство `Phone`, чтобы не было предупреждения?"
    options:
      - "`public string? Phone { get; set; }`"
      - "`public string Phone { get; set; } = null!;`"
      - "`public required string Phone { get; set; }`"
      - "`public string Phone { get; set; }` и игнорировать предупреждение"
    answer: 0
    explain: |
      Отсутствие телефона — нормальная ситуация, значит, тип должен допускать `null`. `required` заставил бы всегда задавать телефон, а `null!` скрыл бы правду от компилятора.
```

```quiz
id: required-init
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var a = new Book { Title = "Мастер и Маргарита", Year = 1967 };
  var b = new Book { Year = 2000 };
  Console.WriteLine(a.Title);

  public class Book
  {
      public required string Title { get; init; }
      public int Year { get; init; }
  }
answer: [2, 7]
explain: |
  `Title` помечен `required`, поэтому его обязательно задавать в инициализаторе. В строке 2 его нет — это ошибка компиляции. Исправить можно, задав `Title` в строке 2, или убрав `required` в строке 7.
```

::::

::::part Null в границах программы

### Что возвращать, если ничего нет

Метод ищет пользователя и не находит. Что вернуть? Есть несколько вариантов, и у каждого своё место.

**Одиночный объект — `null` с `T?`:**

```csharp
User? FindById(int id) => _users.FirstOrDefault(u => u.Id == id);
```

Знак `?` в типе результата честно говорит вызывающему: «проверь на `null`». Компилятор напомнит, если не проверить.

**Коллекция — пустая коллекция, никогда не `null`:**

```csharp
IReadOnlyList<Order> OrdersOf(int userId) =>
    _orders.Where(o => o.UserId == userId).ToList();  // если заказов нет — пустой список
```

Тот, кто вызывает, просто пишет `foreach`. Если бы метод мог вернуть `null`, каждому вызову понадобилась бы проверка, а забытая проверка — это падение.

**Try-шаблон — `bool` и `out`:**

```csharp
if (int.TryParse(input, out int number))
    Console.WriteLine(number);
```

Удобен, когда отсутствие результата — обычное дело, и нужно сразу ветвиться.

**Исключение** — если отсутствие означает ошибку программы: «пользователь с таким id обязан существовать».

### Проверка аргументов

Аннотации — это **обещание**, а не гарантия. В метод с параметром `string name` всё равно может прийти `null`: из кода без nullable, из библиотеки, через `!`. Поэтому публичные методы проверяют аргументы в начале:

```csharp
public void Register(string email)
{
    ArgumentNullException.ThrowIfNull(email);  // бросит ArgumentNullException с именем параметра
    // дальше email точно не null
}
```

`ThrowIfNull` сам подставит имя параметра в сообщение. Для строк есть ещё `ArgumentException.ThrowIfNullOrEmpty` и `ThrowIfNullOrWhiteSpace`.

### Данные снаружи

Данные из JSON, базы данных, HTTP-запроса приходят от людей и других программ. Свойство `string Name` в классе запроса ничего не гарантирует: клиент может не прислать поле, и после чтения JSON там будет `null`. Поэтому входные данные **проверяют** (валидируют) на границе программы, а внутри уже доверяют типам.

```quiz
id: return-empty
type: choice
prompt: Метод возвращает список заказов пользователя. Что вернуть, если заказов нет?
options:
  - "Пустой список"
  - "null"
  - "Бросить исключение"
  - "Список с одним элементом null"
answer: 0
explain: |
  Для коллекций соглашение простое: пустая коллекция вместо `null`. Тогда вызывающий код просто перебирает результат без проверок и не падает.
variants:
  - prompt: Метод ищет один товар по артикулу, и товара может не быть — это обычная ситуация. Какой тип результата честнее всего?
    options:
      - "`Product?` — и вернуть null, если товара нет"
      - "`Product` — и вернуть null, если товара нет"
      - "`List<Product>` — и вернуть null, если товара нет"
      - "`Product` — и вернуть new Product() с пустыми полями"
    answer: 0
    explain: |
      `Product?` прямо говорит, что результата может не быть, и компилятор напомнит о проверке. `Product` с `null` обманывает компилятор, а пустой объект легко принять за настоящий товар.
```

```quiz
id: throw-if-null
type: output
prompt: Что выведет код?
code: |
  try
  {
      Greet(null!);
  }
  catch (ArgumentNullException e)
  {
      Console.WriteLine(e.ParamName);
  }

  static void Greet(string name)
  {
      ArgumentNullException.ThrowIfNull(name);
      Console.WriteLine("Привет, " + name);
  }
answer: "name"
explain: |
  `!` заглушил предупреждение, и `null` всё-таки попал в метод. `ThrowIfNull` бросил `ArgumentNullException` и сам подставил имя параметра — `name`. До приветствия дело не дошло.
variants:
  - code: |
      try
      {
          Save(null!, "data");
      }
      catch (ArgumentNullException e)
      {
          Console.WriteLine(e.ParamName);
      }

      static void Save(string path, string content)
      {
          ArgumentNullException.ThrowIfNull(content);
          ArgumentNullException.ThrowIfNull(path);
          Console.WriteLine("сохранено");
      }
    answer: "path"
    explain: |
      `content` не `null`, первая проверка проходит. Вторая находит `null` в `path` и бросает исключение с этим именем.
```

:::level middle

### Атрибуты для анализа

Компилятор не заглядывает внутрь чужих методов. Как ему понять, что после `string.IsNullOrEmpty(s) == false` строка не `null`? Для этого методы размечают атрибутами из `System.Diagnostics.CodeAnalysis`:

```csharp
public static bool TryFind(int id, [NotNullWhen(true)] out User? user)
{
    user = _users.FirstOrDefault(u => u.Id == id);
    return user is not null;
}

if (TryFind(5, out var user))
    Console.WriteLine(user.Name);  // предупреждения нет: при true user не null
```

- `[NotNullWhen(true)]` — если метод вернул `true`, параметр не `null`;
- `[MemberNotNull(nameof(Field))]` — после вызова метода поле не `null` (удобно для метода `Init`, который вызывают из конструкторов);
- `[return: NotNullIfNotNull(nameof(text))]` — результат не `null`, если не `null` аргумент.

### T? в обобщениях

Для неограниченного `T` запись `T?` означает «может быть default». Для ссылочных типов это `null`, а для `int` — `0`, а не `int?`! Чтобы получить настоящий `Nullable<T>`, нужно ограничение `where T : struct`.

```quiz
id: notnullwhen
type: choice
level: middle
prompt: "Что сообщает компилятору атрибут `[NotNullWhen(true)]` на параметре `out string? value`?"
options:
  - "Если метод вернул true, value не null"
  - "Метод всегда возвращает true"
  - "value никогда не бывает null"
  - "Если value не null, метод бросает исключение"
answer: 0
explain: |
  Атрибут связывает результат метода с состоянием параметра. После `if (TryGet(out var v))` компилятор не будет предупреждать при обращении к `v`.
```

:::

::::

::::practice

```quiz
id: full-name-task
type: code
lang: csharp
prompt: |
  Допишите метод `FullName`. Он собирает строку «Фамилия Имя Отчество». Отчество может быть `null` или состоять из пробелов — тогда его не пишут. Если `last` или `first` равен `null`, бросьте `ArgumentNullException`.
starter: |
  public static class Names
  {
      public static string FullName(string last, string first, string? middle)
      {
      }
  }
tests: |
  Assert.Equal("Иванов Иван Иванович", Names.FullName("Иванов", "Иван", "Иванович"));
  Assert.Equal("Смит Джон", Names.FullName("Смит", "Джон", null));
  Assert.Equal("Смит Джон", Names.FullName("Смит", "Джон", "   "));
  Assert.Throws<ArgumentNullException>(() => Names.FullName(null!, "Иван", null));
  Assert.Throws<ArgumentNullException>(() => Names.FullName("Иванов", null!, null));
solution: |
  public static class Names
  {
      public static string FullName(string last, string first, string? middle)
      {
          ArgumentNullException.ThrowIfNull(last);
          ArgumentNullException.ThrowIfNull(first);

          if (string.IsNullOrWhiteSpace(middle))
              return $"{last} {first}";

          return $"{last} {first} {middle}";
      }
  }
explain: |
  Обязательные параметры проверяются в начале метода. `string.IsNullOrWhiteSpace` покрывает и `null`, и строку из пробелов, и после проверки компилятор знает, что `middle` не `null`.
variants:
  - prompt: |
      Допишите метод `Address`. Он собирает строку «Город, улица, кв. N». Номер квартиры `int?` может отсутствовать — тогда часть «, кв. N» не пишут. Если `city` или `street` равен `null`, бросьте `ArgumentNullException`.
    starter: |
      public static class Addresses
      {
          public static string Address(string city, string street, int? flat)
          {
          }
      }
    tests: |
      Assert.Equal("Пермь, Ленина 5, кв. 12", Addresses.Address("Пермь", "Ленина 5", 12));
      Assert.Equal("Пермь, Ленина 5", Addresses.Address("Пермь", "Ленина 5", null));
      Assert.Throws<ArgumentNullException>(() => Addresses.Address(null!, "Ленина 5", 1));
      Assert.Throws<ArgumentNullException>(() => Addresses.Address("Пермь", null!, 1));
    solution: |
      public static class Addresses
      {
          public static string Address(string city, string street, int? flat)
          {
              ArgumentNullException.ThrowIfNull(city);
              ArgumentNullException.ThrowIfNull(street);

              return flat is null
                  ? $"{city}, {street}"
                  : $"{city}, {street}, кв. {flat}";
          }
      }
    explain: |
      `int?` — это `Nullable<int>`, его проверяют так же: `is null`. При интерполяции значение `int?` выводится как число.
```

```quiz
id: find-user-task
type: code
lang: csharp
prompt: |
  Допишите класс `UserStore`.
  - `Find(string email)` возвращает пользователя с таким email (без учёта регистра) или `null`.
  - `TryFind(string email, out User? user)` возвращает `true` и пользователя, если он найден, иначе `false` и `null`.
  - `ByCity(string city)` возвращает список пользователей из города; если таких нет — пустой список, не `null`.
starter: |
  public record User(string Email, string City);

  public class UserStore(List<User> users)
  {
      public User? Find(string email)
      {
      }

      public bool TryFind(string email, out User? user)
      {
      }

      public List<User> ByCity(string city)
      {
      }
  }
tests: |
  var store = new UserStore(new List<User>
  {
      new("anna@mail.ru", "Казань"),
      new("boris@mail.ru", "Омск"),
      new("vera@mail.ru", "Казань")
  });
  Assert.Equal("Омск", store.Find("BORIS@mail.ru")?.City);
  Assert.Null(store.Find("none@mail.ru"));
  Assert.True(store.TryFind("vera@mail.ru", out var v));
  Assert.Equal("Казань", v!.City);
  Assert.False(store.TryFind("x@mail.ru", out var x));
  Assert.Null(x);
  Assert.Equal(2, store.ByCity("Казань").Count);
  Assert.NotNull(store.ByCity("Сочи"));
  Assert.Equal(0, store.ByCity("Сочи").Count);
solution: |
  public record User(string Email, string City);

  public class UserStore(List<User> users)
  {
      public User? Find(string email) =>
          users.FirstOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));

      public bool TryFind(string email, out User? user)
      {
          user = Find(email);
          return user is not null;
      }

      public List<User> ByCity(string city) =>
          users.Where(u => u.City == city).ToList();
  }
explain: |
  `FirstOrDefault` возвращает `null` для ссылочного типа, если ничего не нашлось — это и отражает тип `User?`. `TryFind` переиспользует `Find`. `Where(...).ToList()` для пустого результата даёт пустой список.
```

::::

::::traps

- **Nullable — только предупреждения.** Во время работы `string` может оказаться `null`, если его туда передали.
- **`= null!` прячет проблему.** Обязательное значение требуйте в конструкторе или через `required`.
- **Коллекции не возвращают `null`.** Пустой список вместо `null`.
- **Публичный метод проверяет аргументы** (`ArgumentNullException.ThrowIfNull`), даже если тип параметра «не null».
- **Данные снаружи** (JSON, база, запрос) проверяют на границе, аннотации им не указ.
- **Проверка без раннего выхода не помогает:** после `if (x is null) Log();` переменная всё ещё «может быть null».

::::

::::summary

```quiz
id: nullable-recall
type: recall
prompt: Как на практике работать с nullable reference types?
answer: |
  **Анализ потока:** компилятор хранит состояние «не null / может быть null» и меняет его после проверок, присваиваний, `??`, паттернов. Ранний выход `if (x is null) return;` делает переменную «не null» до конца метода. Это предупреждения, не проверки во время работы.
  **Свойства (CS8618):** значение по умолчанию (`= ""`, `= new()`), конструктор или позиционная запись, `required` (задать в инициализаторе обязательно), либо честный `string?`, если значения может не быть. `= null!` — только если значение гарантированно заполнит фреймворк.
  **Границы:** один объект — `T?` и `null`; коллекция — пустая, не `null`; Try-шаблон `bool TryX(out T? x)`; исключение, если отсутствие — ошибка. Публичные методы проверяют аргументы `ArgumentNullException.ThrowIfNull`. Внешние данные валидируют.
  **Middle:** атрибуты `[NotNullWhen(true)]`, `[MemberNotNull]`, `[NotNullIfNotNull]`; `T?` без ограничения — это «может быть default», а не `Nullable<T>`.
```

::::

::::test

```quiz
id: test-runtime
type: choice
part: "Как компилятор следит за null"
prompt: Что изменится во время работы программы, если включить `<Nullable>enable</Nullable>`?
options:
  - "Ничего: появятся только предупреждения при компиляции"
  - "При записи null в string будет исключение"
  - "string начнёт храниться в стеке"
  - "Все строки станут по умолчанию пустыми"
answer: 0
explain: |
  Режим nullable влияет только на анализ кода компилятором. Скомпилированная программа работает так же, как без него.
```

```quiz
id: test-guard
type: find-bug
part: "Как компилятор следит за null"
prompt: В какой строке компилятор предупредит о возможном разыменовании null?
code: |
  static string Initial(string? name)
  {
      if (name is null || name.Length == 0)
          return "?";
      string upper = name.ToUpper();
      string? first = upper.Length > 0 ? upper[..1] : null;
      return first.ToLower();
  }
answer: 7
explain: |
  `name` проверен в строке 3: в `||` вторая часть выполняется, только если первая ложна. А `first` может быть `null` по условию в строке 6, и в строке 7 его разыменовывают без проверки.
```

```quiz
id: test-states
type: multi
part: "Как компилятор следит за null"
prompt: "Переменная `string? s`. После каких конструкций в той же ветке компилятор считает её не null?"
options:
  - "Внутри `if (s is not null) { ... }`"
  - "Внутри `if (s != null) { ... }`"
  - "После `ArgumentNullException.ThrowIfNull(s);`"
  - "После `Console.WriteLine(s?.Length);`"
answer: [0, 1, 2]
explain: |
  Проверки на `null` и `ThrowIfNull` (он размечен атрибутами) дают состояние «не null». `s?.Length` безопасно обращается к строке, но ничего не доказывает о самой `s`.
```

```quiz
id: test-warning-build
type: choice
part: "Как компилятор следит за null"
prompt: В проекте включён nullable, и есть предупреждение о возможном null. Что произойдёт при сборке без дополнительных настроек?
options:
  - "Проект соберётся, предупреждение будет показано"
  - "Сборка остановится с ошибкой"
  - "Компилятор сам добавит проверку на null"
  - "Строка с предупреждением будет пропущена"
answer: 0
explain: |
  Предупреждения не останавливают сборку, если не включить `TreatWarningsAsErrors`. Но каждое из них — вероятное место будущего `NullReferenceException`.
```

```quiz
id: test-cs8618
type: choice
part: "Свойства и конструкторы"
prompt: "Почему компилятор предупреждает о `public string Name { get; set; }` в обычном классе?"
options:
  - "Тип обещает строку, но после new объект будет содержать null"
  - "Свойства string нельзя делать изменяемыми"
  - "Нужно писать string? для всех свойств"
  - "У свойства нет поля, и компилятор не может его создать"
answer: 0
explain: |
  Без инициализации свойство после конструктора равно `null`, а тип `string` говорит, что `null` там не бывает. Компилятор указывает на это противоречие.
```

```quiz
id: test-fix-ways
type: multi
part: "Свойства и конструкторы"
prompt: "Какие способы честно убирают предупреждение о неинициализированном свойстве `string Title`?"
options:
  - "Задать значение по умолчанию `= \"\";`, если пустой заголовок допустим"
  - "Принимать заголовок в конструкторе"
  - "Пометить свойство `required`"
  - "Написать `= null!;` в обычном классе"
answer: [0, 1, 2]
explain: |
  Значение по умолчанию, конструктор и `required` гарантируют, что после создания в свойстве будет строка. `null!` только заглушает компилятор: там по-прежнему `null`.
```

```quiz
id: test-required
type: output
part: "Свойства и конструкторы"
prompt: Что выведет код?
code: |
  var p = new Profile { Login = "anna" };
  Console.WriteLine($"{p.Login} {p.Bio ?? "нет"} {p.Tags.Count}");

  public class Profile
  {
      public required string Login { get; init; }
      public string? Bio { get; init; }
      public List<string> Tags { get; } = new();
  }
answer: "anna нет 0"
explain: |
  `Login` задан, как требует `required`. `Bio` не задан и равен `null`, поэтому `??` подставляет «нет». `Tags` инициализирован пустым списком.
```

```quiz
id: test-return-collection
type: choice
part: "Null в границах программы"
prompt: "Метод `GetTags()` иногда возвращает null вместо пустого списка. Чем это плохо?"
options:
  - "Каждому вызову нужна проверка, а забытая проверка приводит к NullReferenceException"
  - "null занимает больше памяти, чем пустой список"
  - "foreach по null просто ничего не делает, так что это не плохо"
  - "Компилятор не позволит вернуть null из такого метода"
answer: 0
explain: |
  `foreach` по `null` бросает `NullReferenceException`. Пустая коллекция избавляет вызывающих от лишних проверок.
```

```quiz
id: test-throw-if-null
type: output
part: "Null в границах программы"
prompt: Что выведет код?
code: |
  string? input = null;
  try
  {
      ArgumentException.ThrowIfNullOrWhiteSpace(input);
      Console.WriteLine("ок");
  }
  catch (ArgumentNullException)
  {
      Console.WriteLine("null");
  }
  catch (ArgumentException)
  {
      Console.WriteLine("пусто");
  }
answer: "null"
explain: |
  Для `null` метод бросает `ArgumentNullException`. Он наследник `ArgumentException`, но первым стоит более точный `catch`.
variants:
  - code: |
      string? input = "   ";
      try
      {
          ArgumentException.ThrowIfNullOrWhiteSpace(input);
          Console.WriteLine("ок");
      }
      catch (ArgumentNullException)
      {
          Console.WriteLine("null");
      }
      catch (ArgumentException)
      {
          Console.WriteLine("пусто");
      }
    answer: "пусто"
    explain: |
      Строка из пробелов не `null`, поэтому метод бросает обычный `ArgumentException`. Его ловит второй `catch`.
```

```quiz
id: test-json
type: choice
part: "Null в границах программы"
prompt: "В классе запроса объявлено `public string Email { get; set; } = \"\";`. Клиент прислал JSON `{\"email\": null}`. Что будет в Email после чтения?"
options:
  - "Скорее всего null: значение из JSON запишется поверх значения по умолчанию"
  - "Пустая строка: тип string не допускает null"
  - "Исключение при компиляции"
  - "Строка \"null\""
answer: 0
explain: |
  Аннотации проверяются только при компиляции. Сериализатор запишет `null` из JSON в свойство. Поэтому внешние данные валидируют отдельно.
```

```quiz
id: test-find-or-try
type: choice
part: "Null в границах программы"
prompt: Когда метод поиска уместнее сделать бросающим исключение, а не возвращающим null?
options:
  - "Когда объект обязан существовать, и его отсутствие — ошибка программы"
  - "Когда объекта часто нет"
  - "Когда метод возвращает коллекцию"
  - "Всегда: исключение надёжнее null"
answer: 0
explain: |
  Исключение — для неожиданных ситуаций. Если отсутствие — обычное дело, честнее `T?` или Try-шаблон.
```

```quiz
id: test-notnullwhen
type: choice
part: "Null в границах программы"
level: middle
prompt: "Зачем у `Dictionary.TryGetValue` параметр `out TValue value` размечен `[MaybeNullWhen(false)]`?"
options:
  - "Чтобы компилятор знал: при false значение может быть null, а при true — нет"
  - "Чтобы TryGetValue работал быстрее"
  - "Чтобы словарь не хранил null"
  - "Чтобы при false бросалось исключение"
answer: 0
explain: |
  Атрибут связывает результат с состоянием `out`-параметра. Внутри `if (dict.TryGetValue(k, out var v))` компилятор не предупреждает об обращении к `v`.
```

```quiz
id: test-generic-default
type: choice
part: "Null в границах программы"
level: middle
prompt: "Что вернёт `static T? First<T>(List<T> list) => list.Count > 0 ? list[0] : default;` для пустого `List<int>`?"
options:
  - "0"
  - "null"
  - "Исключение"
  - "-1"
answer: 0
explain: |
  Для неограниченного `T` запись `T?` не превращает `int` в `int?`. `default` для `int` — это 0. Настоящий `Nullable<T>` получится только с ограничением `where T : struct`.
```

::::
