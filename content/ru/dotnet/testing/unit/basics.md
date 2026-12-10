---
id: testing.unit.basics
title: Юнит-тесты и xUnit
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 1
requires: [efcore.concurrency.concurrency]
quickCheck: [aaa-pattern, fact-theory, test-isolation, what-to-test]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-why-tests
type: choice
prompt: Вы поменяли формулу скидки. Как без тестов убедиться, что старые сценарии не сломались?
options:
  - "Только вручную пройти все сценарии заново — долго и легко что-то пропустить"
  - "Компилятор сам проверит логику"
  - "Никак не нужно: если код собрался, он работает"
  - "Посмотреть логи production"
answer: 0
explain: |
  Тесты фиксируют ожидаемое поведение. После изменения они за секунды проверяют все известные сценарии сразу.
```

::::

::::part Устройство теста

### Что такое юнит-тест

**Юнит-тест** проверяет маленький кусок кода — обычно один метод или класс — **изолированно**: без базы, сети, файлов и часов. Поэтому он выполняется за миллисекунды, а его падение сразу указывает на место ошибки.

Типичный проект: рядом с `Shop.Core` лежит `Shop.Core.Tests` со ссылкой на тестируемый проект. Запуск — `dotnet test` или окно тестов в IDE.

### Arrange — Act — Assert

Каждый тест делится на три шага:

```csharp
public class DiscountCalculatorTests
{
    [Fact]
    public void Apply_OrderOver1000_Gives10PercentOff()
    {
        // Arrange — подготовить объект и данные
        var calculator = new DiscountCalculator();

        // Act — выполнить одно проверяемое действие
        var total = calculator.Apply(1500m);

        // Assert — проверить результат
        Assert.Equal(1350m, total);
    }
}
```

- **Arrange** — создать объекты и входные данные.
- **Act** — **одно** действие, которое проверяется.
- **Assert** — сравнить результат с ожиданием.

### Имя теста — это документация

Упавший тест в CI видят по имени. Популярная схема: `Метод_Условие_ОжидаемыйРезультат` — `Apply_OrderOver1000_Gives10PercentOff`. По имени понятно, что сломалось, ещё до чтения кода.

### Проверки xUnit

| Проверка | Что проверяет |
|---|---|
| `Assert.Equal(expected, actual)` | равенство; для коллекций — поэлементно |
| `Assert.True(cond)` / `False` | условие |
| `Assert.Null(x)` / `NotNull` | null |
| `Assert.Throws<T>(() => ...)` | что код бросает исключение типа `T` (ровно `T`) |
| `await Assert.ThrowsAsync<T>(...)` | то же для асинхронного кода |
| `Assert.Contains(item, list)` | элемент в коллекции |

Порядок аргументов важен: **сначала ожидаемое, потом фактическое**. Иначе сообщение об ошибке будет вводить в заблуждение: «Expected: 1340, Actual: 1350» вместо наоборот.

```quiz
id: aaa-pattern
type: choice
prompt: "Что должно быть в шаге Act теста?"
options:
  - "Одно действие, поведение которого проверяется"
  - "Создание всех объектов и данных"
  - "Все проверки результата"
  - "Очистка базы данных"
answer: 0
explain: |
  Arrange — подготовка, Act — одно проверяемое действие, Assert — проверки. Несколько действий в Act обычно значат, что тест проверяет сразу несколько вещей.
variants:
  - prompt: Тест назван Apply_EmptyCart_ReturnsZero. Что можно понять из имени?
    options:
      - "Проверяется метод Apply: для пустой корзины он должен вернуть 0"
      - "Тест проверяет, что корзина пустая"
      - "Тест возвращает ноль при успехе"
      - "Ничего, имя теста не важно"
    explain: |
      Схема `Метод_Условие_Ожидание` позволяет понять причину падения по одному имени.
```

```quiz
id: assert-order
type: choice
prompt: "Тест содержит Assert.Equal(total, 1350m), где total — результат метода. Чем это плохо?"
options:
  - "Аргументы перепутаны: при падении сообщение покажет фактическое значение как ожидаемое"
  - "Тест не скомпилируется"
  - "Assert.Equal не сравнивает decimal"
  - "Ничем"
answer: 0
explain: |
  Сначала ожидаемое, потом фактическое. Проверка сработает и так, но сообщение об ошибке собьёт с толку.
```

::::

::::part Fact, Theory и жизненный цикл

### Fact и Theory

`[Fact]` — тест без параметров. `[Theory]` — один тест, запускаемый на **наборе данных**:

```csharp
[Theory]
[InlineData(0, 0)]
[InlineData(999, 999)]
[InlineData(1000, 900)]
[InlineData(1500, 1350)]
public void Apply_ReturnsExpectedTotal(decimal amount, decimal expected)
{
    var calculator = new DiscountCalculator();
    Assert.Equal(expected, calculator.Apply(amount));
}
```

Каждая строка `InlineData` — отдельный тест в отчёте. Это удобно для граничных значений: 999, 1000, 1001. Данные из метода или свойства — `[MemberData(nameof(Cases))]`, из класса — `[ClassData]`.

### Новый экземпляр на каждый тест

xUnit создаёт **новый объект тестового класса для каждого теста**. Подготовку пишут в конструкторе, очистку — в `Dispose` (класс реализует `IDisposable`). Поля не переносят состояние между тестами — и это хорошо: тесты не должны зависеть друг от друга и от порядка запуска.

Если подготовка дорогая (запустить контейнер с базой), её делят между тестами:

- `IClassFixture<T>` — один объект `T` на все тесты класса;
- `ICollectionFixture<T>` — один на группу классов.

Тесты разных классов xUnit по умолчанию запускает **параллельно**, тесты одного класса — последовательно. Общее изменяемое состояние (статические поля, одна база) — частая причина «плавающих» тестов.

### Асинхронные тесты

Тест может быть `async Task`:

```csharp
[Fact]
public async Task GetAsync_UnknownId_ReturnsNull()
{
    var repo = new InMemoryOrderRepository();
    Assert.Null(await repo.GetAsync(42));
}
```

Не `async void`: такой тест не дождутся, и ошибка в нём может пройти незамеченной.

```quiz
id: fact-theory
type: choice
prompt: Нужно проверить метод на десяти парах «вход — ожидаемый результат». Как это сделать в xUnit?
options:
  - "Один [Theory] с десятью [InlineData]"
  - "Десять одинаковых методов [Fact]"
  - "Один [Fact] с циклом по парам"
  - "Это невозможно"
answer: 0
explain: |
  Каждая строка данных — отдельный тест в отчёте, и упавший случай сразу виден. В цикле внутри `[Fact]` тест остановится на первой ошибке и не покажет остальные.
variants:
  - prompt: Чем [Theory] отличается от [Fact]?
    options:
      - "Theory принимает параметры и запускается для каждого набора данных"
      - "Theory выполняется только в Release"
      - "Fact может быть асинхронным, а Theory — нет"
      - "Ничем"
    explain: |
      Данные приходят из `[InlineData]`, `[MemberData]` или `[ClassData]`.
```

```quiz
id: test-isolation
type: choice
prompt: В тестовом классе есть поле List<int> _items. Первый тест добавляет в него элемент. Что увидит второй тест?
options:
  - "Пустой список: xUnit создаёт новый экземпляр класса для каждого теста"
  - "Список с элементом из первого теста"
  - "Зависит от порядка запуска"
  - "null"
answer: 0
explain: |
  Это изоляция по умолчанию. Общее состояние между тестами нужно явно: фикстуры или статические поля (последних лучше избегать).
variants:
  - prompt: Где в xUnit пишут подготовку, общую для всех тестов класса, и очистку после каждого теста?
    options:
      - "В конструкторе тестового класса и в Dispose"
      - "В методах с атрибутами [SetUp] и [TearDown]"
      - "В статическом конструкторе"
      - "Только в каждом тесте отдельно"
    explain: |
      `[SetUp]`/`[TearDown]` — это NUnit. В xUnit конструктор и `Dispose` вызываются для каждого теста.
```

::::

::::part Что и как тестировать

### Тестируйте поведение, а не реализацию

Хороший тест проверяет **наблюдаемый результат**: что вернул метод, какое исключение бросил, что изменилось в состоянии. Тест, который знает, какие приватные методы вызываются внутри, ломается при любом рефакторинге, хотя поведение не изменилось.

- Приватные методы отдельно не тестируют — только через публичные.
- Один тест — один сценарий. Несколько `Assert` на один результат — нормально.

### Что тестировать в первую очередь

- **Бизнес-логику**: расчёты, правила, валидацию, переходы состояний.
- **Граничные значения**: 0, пусто, `null`, ровно на границе условия, максимальные значения.
- **Ошибочные сценарии**: неверный ввод должен давать понятное исключение или результат.
- **Найденные баги**: сначала тест, который воспроизводит ошибку, потом исправление.

Тривиальные свойства, автогенерированный код и чужие библиотеки не тестируют.

### Детерминированность

Тест должен давать **один и тот же результат** при каждом запуске. Источники «плавающих» тестов:

- `DateTime.Now`, `Guid.NewGuid()`, `Random` внутри кода;
- общая база или файлы;
- параллельные тесты с общим состоянием;
- реальная сеть и таймауты.

Решение — передавать зависимость снаружи: например, время через `TimeProvider` или свой интерфейс часов, а в тесте подставлять фиксированное значение.

### Покрытие

**Покрытие кода** (coverage) показывает, какие строки выполнялись во время тестов (`coverlet`, `dotnet test --collect:"XPlat Code Coverage"`). Полезно, чтобы найти непроверенные места. Но 100 % покрытия не значит, что код правильный: строка может выполниться без единой проверки результата.

:::level middle

### TDD

**Test-Driven Development**: сначала пишется падающий тест (red), затем минимальный код, чтобы он прошёл (green), затем код улучшается при зелёных тестах (refactor). Плюс — код сразу получается тестируемым, а требования формулируются заранее.

### Пирамида тестов

Внизу — много быстрых юнит-тестов, посередине — меньше интеграционных (с базой, HTTP), наверху — немного end-to-end (через UI). Чем выше, тем тесты медленнее, дороже в поддержке и тем менее точно указывают на причину ошибки.

### Мутационное тестирование

Инструменты вроде Stryker.NET вносят в код мелкие изменения (`>` на `>=`, `+` на `-`) и проверяют, упадёт ли хоть один тест. Выжившая «мутация» показывает место, которое тесты на самом деле не проверяют, даже если покрытие 100 %.

```quiz
id: tdd-cycle
type: choice
prompt: В каком порядке идут шаги TDD?
options:
  - "Падающий тест → минимальный код до зелёного → рефакторинг"
  - "Код → тест → рефакторинг"
  - "Рефакторинг → тест → код"
  - "Тест → рефакторинг → код"
answer: 0
explain: |
  Red — Green — Refactor. Падение теста в начале доказывает, что тест действительно что-то проверяет.
```

:::

```quiz
id: what-to-test
type: choice
prompt: Метод возвращает скидку 10 % для сумм от 1000. Какой набор входов проверяет его лучше всего?
options:
  - "0, 999, 1000, 1001 — граничные значения вокруг условия"
  - "500, 2000, 5000"
  - "Только 1500"
  - "Случайные суммы при каждом запуске"
answer: 0
explain: |
  Ошибки чаще всего прячутся на границах: `>` вместо `>=`. Случайные данные делают тест недетерминированным.
variants:
  - prompt: Нужно ли писать отдельные тесты на приватные методы класса?
    options:
      - "Нет: их проверяют через публичное поведение"
      - "Да, через рефлексию"
      - "Да, сделав их public"
      - "Да, иначе покрытие будет неполным"
    explain: |
      Тест на детали реализации ломается при рефакторинге, даже если поведение не менялось.
```

```quiz
id: flaky-test
type: choice
prompt: Тест проверяет, что заказ, созданный «сегодня», попадает в отчёт за день. Иногда около полуночи он падает. Почему и как исправить?
options:
  - "Код и тест берут DateTime.Now в разные моменты; время нужно передавать в код снаружи (TimeProvider) и фиксировать в тесте"
  - "xUnit не поддерживает даты"
  - "Нужно добавить Thread.Sleep"
  - "Нужно запускать тест только днём"
answer: 0
explain: |
  Скрытая зависимость от текущего времени делает тест недетерминированным. Подставленное время делает его стабильным.
```

::::

::::practice

```quiz
id: check-task
type: code
lang: csharp
prompt: |
  Допишите `Check.Equal` — упрощённую проверку из тестовой библиотеки. Если `expected` и `actual` равны (`object.Equals`), ничего не делать. Иначе бросить `CheckException` с сообщением `"Expected: <expected>, Actual: <actual>"`; `null` выводится как `null`. Для последовательностей (`IEnumerable<T>`, но не `string`) сравнение поэлементное, а при расхождении сообщение такое: `"Collections differ at index <i>. Expected: <e>, Actual: <a>"`; если одна последовательность короче, на месте недостающего элемента пишется `<end>`.
starter: |
  public class CheckException : Exception
  {
      public CheckException(string message) : base(message) { }
  }

  public static class Check
  {
      public static void Equal<T>(T expected, T actual)
      {
      }
  }
tests: |
  Check.Equal(5, 5);
  Check.Equal("a", "a");
  Check.Equal<string?>(null, null);

  var e1 = Assert.Throws<CheckException>(() => Check.Equal(1350m, 1340m));
  Assert.Equal("Expected: 1350, Actual: 1340", e1.Message);

  var e2 = Assert.Throws<CheckException>(() => Check.Equal<string?>("x", null));
  Assert.Equal("Expected: x, Actual: null", e2.Message);

  Check.Equal(new List<int> { 1, 2, 3 }, new List<int> { 1, 2, 3 });
  var e3 = Assert.Throws<CheckException>(() => Check.Equal(new List<int> { 1, 2, 3 }, new List<int> { 1, 5, 3 }));
  Assert.Equal("Collections differ at index 1. Expected: 2, Actual: 5", e3.Message);

  var e4 = Assert.Throws<CheckException>(() => Check.Equal<IEnumerable<int>>(new[] { 1, 2 }, new List<int> { 1, 2, 7 }));
  Assert.Equal("Collections differ at index 2. Expected: <end>, Actual: 7", e4.Message);

  var e5 = Assert.Throws<CheckException>(() => Check.Equal("abc", "abd"));
  Assert.Equal("Expected: abc, Actual: abd", e5.Message);
solution: |
  public class CheckException : Exception
  {
      public CheckException(string message) : base(message) { }
  }

  public static class Check
  {
      public static void Equal<T>(T expected, T actual)
      {
          if (expected is System.Collections.IEnumerable e && actual is System.Collections.IEnumerable a
              && expected is not string && actual is not string)
          {
              var left = e.Cast<object?>().ToList();
              var right = a.Cast<object?>().ToList();
              for (int i = 0; i < Math.Max(left.Count, right.Count); i++)
              {
                  bool hasLeft = i < left.Count, hasRight = i < right.Count;
                  if (hasLeft && hasRight && Equals(left[i], right[i])) continue;
                  throw new CheckException(
                      $"Collections differ at index {i}. Expected: {(hasLeft ? Show(left[i]) : "<end>")}, Actual: {(hasRight ? Show(right[i]) : "<end>")}");
              }
              return;
          }

          if (!Equals(expected, actual))
              throw new CheckException($"Expected: {Show(expected)}, Actual: {Show(actual)}");
      }

      private static string Show(object? value) =>
          value is null ? "null" : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "null";
  }
explain: |
  Так устроен `Assert.Equal`: равенство через `Equals`, а для коллекций — поэлементно с указанием места расхождения. Поэтому важен порядок аргументов: сообщение строится из того, что передано как «ожидаемое».
variants:
  - prompt: |
      Допишите `TheoryRunner.Run` — модель `[Theory]`. Метод получает проверяемую функцию `func` и набор случаев `(Input, Expected)`. Каждый случай выполняется независимо: если результат равен ожидаемому — `"case <номер с 1>: passed"`; если не равен — `"case <n>: failed, expected <e>, got <a>"`; если функция бросила исключение — `"case <n>: error <имя типа исключения>"`. Падение одного случая не останавливает остальные.
    starter: |
      public static class TheoryRunner
      {
          public static List<string> Run(Func<decimal, decimal> func, List<(decimal Input, decimal Expected)> cases)
          {
          }
      }
    tests: |
      decimal Discount(decimal amount)
      {
          if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
          return amount > 1000 ? amount * 0.9m : amount;
      }

      var report = TheoryRunner.Run(Discount, new List<(decimal, decimal)>
      {
          (0m, 0m),
          (999m, 999m),
          (1000m, 900m),
          (1500m, 1350m),
          (-1m, 0m),
      });
      Assert.Equal(new List<string>
      {
          "case 1: passed",
          "case 2: passed",
          "case 3: failed, expected 900, got 1000",
          "case 4: passed",
          "case 5: error ArgumentOutOfRangeException",
      }, report);
      Assert.Equal(new List<string>(), TheoryRunner.Run(Discount, new List<(decimal, decimal)>()));
    solution: |
      public static class TheoryRunner
      {
          public static List<string> Run(Func<decimal, decimal> func, List<(decimal Input, decimal Expected)> cases)
          {
              var report = new List<string>();
              for (int i = 0; i < cases.Count; i++)
              {
                  var (input, expected) = cases[i];
                  try
                  {
                      var actual = func(input);
                      report.Add(actual == expected
                          ? $"case {i + 1}: passed"
                          : $"case {i + 1}: failed, expected {expected.ToString(System.Globalization.CultureInfo.InvariantCulture)}, got {actual.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
                  }
                  catch (Exception ex)
                  {
                      report.Add($"case {i + 1}: error {ex.GetType().Name}");
                  }
              }
              return report;
          }
      }
    explain: |
      Граничный случай 1000 нашёл ошибку: в условии `>` вместо `>=`. Именно поэтому каждая строка `[InlineData]` — отдельный тест: один упавший случай не скрывает остальные.
```

```quiz
id: clock-task
type: code
lang: csharp
prompt: |
  Сделайте код тестируемым. `HappyHour.Price` возвращает цену со скидкой 20 % с 17:00 включительно до 19:00 не включительно, иначе полную цену. Текущее время берите **не** из `DateTime.Now`, а из переданного в конструктор `TimeProvider` (`GetLocalNow()`). В тестах используется готовый `FixedTime`.
starter: |
  public class FixedTime : TimeProvider
  {
      private readonly DateTimeOffset _now;
      public FixedTime(DateTimeOffset now) => _now = now;
      public override DateTimeOffset GetUtcNow() => _now;
      public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
  }

  public class HappyHour
  {
      public HappyHour(TimeProvider time)
      {
      }

      public decimal Price(decimal price)
      {
      }
  }
tests: |
  DateTimeOffset At(int h, int m) => new DateTimeOffset(2026, 12, 10, h, m, 0, TimeSpan.Zero);

  Assert.Equal(100m, new HappyHour(new FixedTime(At(16, 59))).Price(100m));
  Assert.Equal(80m, new HappyHour(new FixedTime(At(17, 0))).Price(100m));
  Assert.Equal(80m, new HappyHour(new FixedTime(At(18, 59))).Price(100m));
  Assert.Equal(100m, new HappyHour(new FixedTime(At(19, 0))).Price(100m));
  Assert.Equal(40m, new HappyHour(new FixedTime(At(17, 30))).Price(50m));
solution: |
  public class FixedTime : TimeProvider
  {
      private readonly DateTimeOffset _now;
      public FixedTime(DateTimeOffset now) => _now = now;
      public override DateTimeOffset GetUtcNow() => _now;
      public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
  }

  public class HappyHour
  {
      private readonly TimeProvider _time;

      public HappyHour(TimeProvider time)
      {
          _time = time;
      }

      public decimal Price(decimal price)
      {
          var hour = _time.GetLocalNow().Hour;
          return hour >= 17 && hour < 19 ? price * 0.8m : price;
      }
  }
explain: |
  С `DateTime.Now` внутри метода тест на 17:00 можно было бы запустить только в 17:00. `TimeProvider` (появился в .NET 8) — стандартная абстракция времени: в приложении регистрируется `TimeProvider.System`, в тестах — фиксированное или управляемое время (`FakeTimeProvider`).
variants:
  - prompt: |
      Допишите `PasswordPolicy.Validate` — метод, удобный для тестирования: он не бросает исключения на первой ошибке, а возвращает **все** нарушения в фиксированном порядке. Правила: длина не меньше 8 — `"too short"`; есть цифра — иначе `"no digit"`; есть заглавная буква — иначе `"no uppercase"`; нет пробелов — иначе `"has spaces"`. `null` считается пустой строкой. Пароль без нарушений — пустой список.
    starter: |
      public static class PasswordPolicy
      {
          public static List<string> Validate(string? password)
          {
          }
      }
    tests: |
      Assert.Equal(new List<string>(), PasswordPolicy.Validate("Secret123"));
      Assert.Equal(new List<string> { "too short", "no digit", "no uppercase" }, PasswordPolicy.Validate("abc"));
      Assert.Equal(new List<string> { "too short", "no digit", "no uppercase" }, PasswordPolicy.Validate(null));
      Assert.Equal(new List<string> { "has spaces" }, PasswordPolicy.Validate("Secret 123"));
      Assert.Equal(new List<string> { "no digit" }, PasswordPolicy.Validate("SecretWord"));
      Assert.Equal(new List<string> { "too short" }, PasswordPolicy.Validate("Abc1234"));
      Assert.Equal(new List<string>(), PasswordPolicy.Validate("Abc12345"));
    solution: |
      public static class PasswordPolicy
      {
          public static List<string> Validate(string? password)
          {
              var p = password ?? "";
              var errors = new List<string>();
              if (p.Length < 8) errors.Add("too short");
              if (!p.Any(char.IsDigit)) errors.Add("no digit");
              if (!p.Any(char.IsUpper)) errors.Add("no uppercase");
              if (p.Any(char.IsWhiteSpace)) errors.Add("has spaces");
              return errors;
          }
      }
    explain: |
      Чистая функция — вход и выход, без скрытого состояния — тестируется проще всего: никаких подготовок и заглушек. Тесты на 7 и 8 символов проверяют границу условия.
```

::::

::::traps

- **Сначала ожидаемое, потом фактическое** в `Assert.Equal`.
- **Новый экземпляр тестового класса на каждый тест**: подготовка в конструкторе, очистка в `Dispose`. `[SetUp]` — это NUnit.
- **Тесты разных классов идут параллельно** — общее изменяемое состояние делает их «плавающими».
- **`async Task`, а не `async void`.**
- **`DateTime.Now`, `Random`, `Guid.NewGuid` внутри кода — недетерминированные тесты.**
- **Тестируйте поведение через публичный API**, не приватные методы.
- **100 % покрытия не значит отсутствия ошибок.**

::::

::::summary

```quiz
id: unit-recall
type: recall
prompt: Как устроены юнит-тесты в xUnit и что делает тест хорошим?
answer: |
  **Юнит-тест:** небольшой кусок кода изолированно, без базы/сети/файлов/часов; миллисекунды.
  **Структура:** Arrange — Act (одно действие) — Assert. Имя `Метод_Условие_Ожидание`.
  **xUnit:** `[Fact]`; `[Theory]` + `[InlineData]`/`[MemberData]`/`[ClassData]` — тест на каждую строку данных. `Assert.Equal(expected, actual)` (коллекции поэлементно), `True/False`, `Null`, `Throws<T>`/`ThrowsAsync<T>`, `Contains`. Тест — `async Task`.
  **Жизненный цикл:** новый экземпляр класса на тест; конструктор/`Dispose`; дорогая подготовка — `IClassFixture`, `ICollectionFixture`. Классы параллельно, тесты класса последовательно.
  **Что тестировать:** бизнес-логика, границы, ошибки, воспроизведённые баги; поведение через публичный API. Детерминированность: время через `TimeProvider`, без общей базы и сети. Покрытие помогает найти пробелы, но не доказывает правильность.
  **Middle:** TDD (red—green—refactor), пирамида тестов, мутационное тестирование.
```

::::

::::test

```quiz
id: test-unit-def
type: choice
part: "Устройство теста"
prompt: Что отличает юнит-тест от интеграционного?
options:
  - "Юнит-тест проверяет небольшой кусок кода изолированно, без базы, сети и файлов"
  - "Юнит-тест всегда проверяет один класс целиком, включая его базу данных"
  - "Юнит-тесты пишут только тестировщики"
  - "Юнит-тест запускается только вручную"
answer: 0
explain: |
  Изоляция делает юнит-тесты быстрыми и точными: падение указывает на конкретное место.
```

```quiz
id: test-throws
type: choice
part: "Устройство теста"
prompt: Метод бросает ArgumentNullException. Пройдёт ли Assert.Throws<ArgumentException>(...)?
options:
  - "Нет: Throws<T> требует исключение ровно типа T, а не наследника"
  - "Да: ArgumentNullException наследуется от ArgumentException"
  - "Да, Throws проверяет любое исключение"
  - "Тест не скомпилируется"
answer: 0
explain: |
  Для «T или наследник» в xUnit есть `Assert.ThrowsAny<T>`.
```

```quiz
id: test-collections-equal
type: choice
part: "Устройство теста"
prompt: "Как Assert.Equal сравнивает два List<int> с одинаковыми элементами?"
options:
  - "Поэлементно — проверка пройдёт"
  - "По ссылке — проверка упадёт, это разные объекты"
  - "Только по количеству элементов"
  - "Не компилируется для коллекций"
answer: 0
explain: |
  Для последовательностей xUnit сравнивает элементы по порядку и при расхождении показывает индекс.
```

```quiz
id: test-act-one
type: choice
part: "Устройство теста"
prompt: Тест вызывает Add, затем Remove, затем Clear и после каждого вызова проверяет состояние. Что с ним не так?
options:
  - "Он проверяет сразу несколько сценариев; при падении непонятно, какой сломался — лучше три теста"
  - "Ничего, так и нужно"
  - "Assert можно писать только один раз"
  - "xUnit запрещает несколько вызовов в тесте"
answer: 0
explain: |
  Один тест — один сценарий. Несколько проверок одного результата допустимы.
```

```quiz
id: test-inline-data
type: choice
part: "Fact, Theory и жизненный цикл"
prompt: "[Theory] с пятью [InlineData], второй случай падает. Что покажет отчёт?"
options:
  - "Пять отдельных тестов: один упавший и четыре прошедших"
  - "Один упавший тест, остальные случаи не выполнятся"
  - "Один прошедший тест"
  - "Ошибку компиляции"
answer: 0
explain: |
  Каждая строка данных — самостоятельный тест.
```

```quiz
id: test-class-fixture
type: choice
part: "Fact, Theory и жизненный цикл"
prompt: Нужно один раз запустить тестовую базу для всех тестов класса. Что использовать в xUnit?
options:
  - "IClassFixture<T>: объект T создаётся один раз и передаётся в конструктор класса"
  - "Конструктор тестового класса"
  - "Статический метод с атрибутом [OneTimeSetUp]"
  - "Это невозможно"
answer: 0
explain: |
  Конструктор вызывается для каждого теста. `[OneTimeSetUp]` — из NUnit.
```

```quiz
id: test-parallel
type: choice
part: "Fact, Theory и жизненный цикл"
prompt: Два тестовых класса работают с одной статической коллекцией, и тесты иногда падают. Почему?
options:
  - "xUnit запускает тесты разных классов параллельно, и они мешают друг другу"
  - "Статические поля в тестах запрещены"
  - "xUnit перемешивает тесты внутри класса"
  - "Это ошибка компилятора"
answer: 0
explain: |
  Общее изменяемое состояние — главная причина плавающих тестов. Его убирают или объединяют классы в одну коллекцию (`[Collection]`), которая выполняется последовательно.
```

```quiz
id: test-async-void
type: choice
part: "Fact, Theory и жизненный цикл"
prompt: Почему асинхронный тест должен возвращать Task, а не void?
options:
  - "Иначе тестовый раннер не сможет дождаться завершения и увидеть исключение"
  - "async void не компилируется"
  - "Task-тесты выполняются параллельно"
  - "Это только соглашение об именовании"
answer: 0
explain: |
  `async void` нельзя ожидать: тест «закончится» на первом `await`.
```

```quiz
id: test-boundary
type: choice
part: "Что и как тестировать"
prompt: Метод бесплатно доставляет заказы от 3000. Какие значения обязательно стоит проверить?
options:
  - "2999 и 3000"
  - "100 и 10 000"
  - "Только 3000"
  - "Любое случайное число"
answer: 0
explain: |
  Значения по обе стороны границы ловят ошибку `>` вместо `>=`.
```

```quiz
id: test-bug-first
type: choice
part: "Что и как тестировать"
prompt: В production найден баг. Какой порядок действий правильный?
options:
  - "Написать тест, который воспроизводит баг и падает, затем исправить код"
  - "Исправить код и проверить вручную"
  - "Исправить код и удалить старые тесты"
  - "Добавить try/catch вокруг метода"
answer: 0
explain: |
  Тест доказывает, что баг воспроизведён и исправлен, и не даст ему вернуться.
```

```quiz
id: test-coverage
type: choice
part: "Что и как тестировать"
prompt: Покрытие кода тестами — 100 %. Что это гарантирует?
options:
  - "Только то, что каждая строка выполнялась во время тестов"
  - "Что в коде нет ошибок"
  - "Что все граничные случаи проверены"
  - "Что тесты быстрые"
answer: 0
explain: |
  Строка может выполниться без проверки результата. Покрытие показывает пробелы, но не качество.
```

```quiz
id: test-pyramid
type: choice
part: "Что и как тестировать"
level: middle
prompt: Почему в пирамиде тестов юнит-тестов больше всего?
options:
  - "Они быстрые, дешёвые в поддержке и точно указывают место ошибки"
  - "Они проверяют систему целиком"
  - "Их проще всего писать без кода"
  - "Интеграционные тесты устарели"
answer: 0
explain: |
  Интеграционные и end-to-end тесты нужны тоже, но они медленнее и при падении указывают на причину менее точно.
```

```quiz
id: test-mutation
type: choice
part: "Что и как тестировать"
level: middle
prompt: Мутационное тестирование заменило в коде >= на >, и все тесты прошли. Что это значит?
options:
  - "Граница условия не проверяется ни одним тестом"
  - "Код работает правильно в обоих вариантах"
  - "Инструмент сломался"
  - "Покрытие ниже 100 %"
answer: 0
explain: |
  Выжившая мутация — место, изменение которого тесты не замечают. Нужен тест на граничное значение.
```

::::
