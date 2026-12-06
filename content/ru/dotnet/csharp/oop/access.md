---
id: csharp.oop.access
title: Модификаторы доступа, const и readonly
level: junior
tracks: [backend, fullstack]
minutes: 25
order: 4
requires: [csharp.oop.struct]
quickCheck: [default-member-access, protected-access, readonly-array, const-vs-readonly]
testMinutes: 6
---

::::warmup

```quiz
id: default-member-access
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  var account = new Account();
  account.Deposit(100);
  Console.WriteLine(account.balance);

  class Account
  {
      decimal balance;

      public void Deposit(decimal amount) => balance += amount;
  }
answer: [3, 7]
explain: |
  У поля `balance` модификатор не указан, а по умолчанию члены класса `private`: доступны только внутри `Account`. Метод `Deposit` открыт, поэтому строка 2 компилируется.
variants:
  - code: |
      var account = new Account();
      account.Deposit(100);
      Console.WriteLine(account.Balance);

      class Account
      {
          public decimal Balance { get; private set; }

          void Deposit(decimal amount) => Balance += amount;
      }
    answer: [2, 9]
    explain: |
      Модификатор у `Deposit` не указан, значит он `private`. Вызвать его снаружи класса нельзя.
```

::::

::::part Модификаторы доступа

Ты уже видел слова `public` и `private`. Они называются **модификаторами доступа** и отвечают на вопрос: **какой код может обращаться** к классу, полю, методу или свойству.

Чаще всего нужны два:

- **`public`** — доступно любому коду;
- **`private`** — доступно только внутри этого же класса (или структуры).

Ещё два встречаются регулярно:

- **`protected`** — внутри класса и в его наследниках. Наследник — это класс, построенный на основе другого класса; о наследовании будет отдельная тема.
- **`internal`** — любому коду в той же сборке. **Сборка** — это то, во что компилируется один проект: файл `.dll` или `.exe`. Проще говоря, `internal` значит «видно внутри моего проекта, но не в других проектах, которые его подключают».

И три редких:

- **`protected internal`** — в той же сборке **или** в наследниках из других сборок. Доступ шире, чем у каждого слова по отдельности.
- **`private protected`** — только в наследниках **и** только внутри той же сборки. Доступ уже, чем у каждого слова по отдельности.
- **`file`** (C# 11) — тип виден только в одном файле.

Пары `protected internal` и `private protected` часто путают. Запомни разницу: первая расширяет доступ («или»), вторая сужает («и»).

### Что если модификатор не написан

- Поля, методы и свойства класса или структуры — `private`.
- Класс, объявленный не внутри другого класса, — `internal`.
- Члены интерфейса — `public` (интерфейсы — отдельная тема).

Например, в коде ниже у поля `balance` модификатора нет, значит оно `private`, и обратиться к нему снаружи нельзя:

```csharp
var account = new Account();
account.Deposit(100);                // можно: метод public
Console.WriteLine(account.balance);  // ошибка: поле private

class Account
{
    decimal balance;

    public void Deposit(decimal amount) => balance += amount;
}
```

### Зачем `internal`

Представь, что ты пишешь библиотеку для других программистов. В ней есть вспомогательные классы, которые нужны только внутри библиотеки. Если сделать их `public`, другие начнут ими пользоваться, и потом их уже не поменяешь без поломки чужого кода. `internal` прячет их от всех, кто подключает библиотеку. Проекту с тестами можно открыть доступ к `internal` с помощью атрибута `InternalsVisibleTo`.

```quiz
id: protected-access
type: choice
prompt: Кто может обратиться к члену с модификатором `protected`?
options:
  - "Сам класс и его наследники"
  - "Любой код в той же сборке"
  - "Только сам класс"
  - "Любой код"
answer: 0
explain: |
  `protected` открывает член для наследников, где бы они ни были, но не для остального кода.
variants:
  - prompt: Кто может обратиться к члену с модификатором `internal`?
    answer: 1
    explain: |
      `internal` — доступ в пределах сборки, то есть проекта. Для кода из других проектов член закрыт.
  - prompt: Кто может обратиться к члену класса, у которого модификатор не указан?
    answer: 2
    explain: |
      Члены класса по умолчанию `private` — видны только внутри самого класса.
```

::::

::::part Инкапсуляция

Вернёмся к банковскому счёту. Правило: баланс не может уйти в минус. Если поле `Balance` публичное, любой код может написать `account.Balance = -1000`, и правило придётся проверять везде, где меняют баланс. Рано или поздно кто-то забудет.

Решение — **инкапсуляция**: спрятать данные объекта и разрешить менять их только через методы, которые сами проверяют правила.

```csharp
class Account
{
    private decimal _balance;  // снаружи не изменить

    public decimal Balance => _balance;  // читать можно

    public void Deposit(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));
        _balance += amount;
    }

    public bool Withdraw(decimal amount)
    {
        if (amount > _balance)
            return false;  // правило «не уходить в минус» — в одном месте
        _balance -= amount;
        return true;
    }
}
```

Как это работает:

- поле `_balance` закрыто — снаружи его не прочитать и не изменить напрямую;
- свойство `Balance` только для чтения — узнать баланс можно, присвоить нельзя;
- изменить баланс можно только через `Deposit` и `Withdraw`, а они проверяют правила.

В итоге получить неправильный баланс просто невозможно: другого пути изменить его нет.

Правило на каждый день: **по умолчанию всё `private`**, а открывай только то, что действительно нужно снаружи. Закрыть уже открытое потом трудно: на него успеет опереться чужой код.

```quiz
id: encapsulation-why
type: choice
prompt: Зачем поле баланса делают приватным, а изменение — через методы?
options:
  - "Чтобы правила изменения проверялись в одном месте и объект не попал в неверное состояние"
  - "Чтобы код работал быстрее"
  - "Потому что публичные поля не компилируются"
  - "Чтобы баланс нельзя было прочитать"
answer: 0
explain: |
  Это инкапсуляция: объект защищает свои данные и сам отвечает за их правильность. Читать баланс при этом можно — через свойство.
```

::::

::::part const, readonly и static readonly

Бывают значения, которые не должны меняться: максимальное число пользователей, дата создания объекта, идентификатор приложения. В C# есть три способа объявить такое значение. Они отличаются тем, **когда** значение становится известно.

### `const` — известно уже при компиляции

```csharp
public const int MaxUsers = 100;
```

Значение записано прямо в коде и не может зависеть от того, что происходит при запуске. Поэтому `const` бывает только у простых типов: числа, `bool`, `char`, `string`, `enum`. `const DateTime Started = DateTime.Now` не скомпилируется: текущее время при компиляции неизвестно.

### `readonly` — задаётся при создании объекта

```csharp
public readonly DateTime Created = DateTime.Now;
```

Поле `readonly` можно присвоить в объявлении или в конструкторе, а потом изменить уже нельзя, даже внутри класса. У каждого объекта своё значение: каждый объект запомнит момент своего создания. Тип может быть любой.

```csharp
class Config
{
    public readonly int Limit = 10;

    public void Change()
    {
        Limit = 20;  // ошибка: это не конструктор
    }
}
```

### `static readonly` — одно значение на весь класс

```csharp
public static readonly Guid AppId = Guid.NewGuid();
```

Слово `static` значит, что поле принадлежит самому классу, а не отдельному объекту (подробно — в теме про `static`). Значение вычисляется один раз при запуске, когда к классу обращаются впервые, и дальше не меняется.

### Сравнение

| | `const` | `readonly` | `static readonly` |
|---|---|---|---|
| Когда известно значение | при компиляции | при создании объекта | при первом обращении к классу |
| Где присвоить | только в объявлении | в объявлении или конструкторе | в объявлении или статическом конструкторе |
| Типы | числа, `bool`, `char`, `string`, `enum` | любые | любые |
| Чьё значение | общее для класса | своё у каждого объекта | общее для класса |

### Ловушка `const` между проектами

Компилятор не ссылается на `const`, а **подставляет его значение** прямо в код, который его использует. Допустим, библиотека объявила `const int Limit = 100`, а твоя программа его использует. Потом библиотеку обновили до `Limit = 200`, а программу не пересобрали. Программа так и будет видеть 100: число 100 вписано в неё при компиляции. Поэтому для значений, которые могут когда-нибудь измениться, в библиотеках используют `static readonly`.

### Ловушка `readonly` со ссылкой

`readonly` запрещает заменить **то, что лежит в поле**. Если в поле лежит ссылка на объект, запрещено заменить ссылку, но менять сам объект по этой ссылке можно:

```csharp
var basket = new Basket();
basket.Items[0] = 42;       // можно: меняется массив, а не ссылка
basket.Items = new int[5];  // ошибка: ссылку заменить нельзя

class Basket
{
    public readonly int[] Items = new int[3];
}
```

Запомни: `readonly` делает неизменяемым поле, а не объект, на который оно указывает.

```quiz
id: readonly-array
type: output
prompt: Что выведет код?
code: |
  var box = new Box();
  box.Values[0] = 7;
  Console.WriteLine(box.Values[0]);

  class Box
  {
      public readonly int[] Values = new int[2];
  }
answer: "7"
explain: |
  `readonly` защищает только саму ссылку: нельзя присвоить `Values` другой массив. Элементы массива менять можно.
```

```quiz
id: const-vs-readonly
type: find-bug
prompt: Код не компилируется. В какой строке ошибка?
code: |
  class Config
  {
      public const int Limit = 10;
      public const DateTime Started = DateTime.Now;
      public readonly DateTime Created = DateTime.Now;
  }
answer: 4
explain: |
  Значение `const` должно быть известно при компиляции, а `DateTime.Now` вычисляется при выполнении. Да и `DateTime` не может быть константой. Здесь подходит `static readonly`.
variants:
  - code: |
      class Config
      {
          public readonly int Limit = 10;

          public void Change()
          {
              Limit = 20;
          }
      }
    answer: [3, 7]
    explain: |
      `readonly` поле присваивается только в объявлении или конструкторе. В обычном методе — ошибка.
```

::::

::::part sealed и partial

### `sealed` — запрет наследования

Слово **`sealed`** («запечатанный») запрещает создавать наследников класса:

```csharp
sealed class Token { }
class Special : Token { }  // ошибка: от sealed-класса наследоваться нельзя
```

Зачем запрещать? Наследник может менять поведение класса и случайно нарушить его правила. Если класс не задумывался для расширения, его запечатывают. Например, `string` — `sealed`: никто не может сделать «свою строку» на её основе.

### `partial` — один класс в нескольких файлах

Слово **`partial`** разрешает разделить один класс на несколько частей, обычно в разных файлах. Компилятор сам склеивает их в один класс:

```csharp
// Order.cs
partial class Order { public int Id { get; set; } }

// Order.Generated.cs
partial class Order { public string Describe() => $"Заказ {Id}"; }
```

Зачем это нужно? Часть кода часто пишет не человек, а программа-генератор: например, по разметке страницы или по схеме базы данных. Генератор пишет свою часть класса в отдельный файл, программист — свою, и они не перезаписывают друг друга. Так устроены формы WinForms, Razor-компоненты и генераторы исходного кода.

Бывают и `partial`-методы: объявление в одной части класса, а реализация — в другой.

```quiz
id: sealed-meaning
type: choice
prompt: Что делает модификатор `sealed` у класса?
options:
  - "Запрещает от него наследоваться"
  - "Запрещает создавать его объекты"
  - "Делает все поля только для чтения"
  - "Разбивает класс на несколько файлов"
answer: 0
explain: |
  От `sealed`-класса нельзя наследоваться. Объекты создавать можно. Разбиение на файлы — это `partial`.
```

:::level middle

**`sealed` и скорость.** Программу при запуске переводит в машинный код JIT-компилятор. Когда он видит вызов виртуального метода (метода, который наследник может переопределить), ему приходится во время работы выяснять, какую версию вызвать. У `sealed`-класса наследников точно нет, поэтому JIT может вызвать метод напрямую. Это называется девиртуализацией. Поэтому многие команды делают классы `sealed` по умолчанию и открывают для наследования только намеренно. С .NET 6 анализатор CA1852 сам предлагает запечатать `internal`-классы, у которых нет наследников.

**Модификатор `file`** (C# 11) делает тип видимым только в одном файле. Его используют генераторы кода, чтобы их вспомогательные классы не конфликтовали по имени с твоими.

:::

::::

::::practice

```quiz
id: account-task
type: code
lang: csharp
prompt: |
  Допишите класс: баланс хранится в приватном поле и наружу только читается. `Deposit` игнорирует неположительные суммы, `Withdraw` возвращает `false` и ничего не меняет, если денег не хватает.
starter: |
  public class Account
  {
      private decimal _balance;

      public decimal Balance => _balance;

      public void Deposit(decimal amount)
      {
      }

      public bool Withdraw(decimal amount)
      {
      }
  }
tests: |
  var account = new Account();
  account.Deposit(200m);
  account.Deposit(0m);
  Assert.Equal(200m, account.Balance);
  Assert.False(account.Withdraw(250m));
  Assert.Equal(200m, account.Balance);
  Assert.True(account.Withdraw(50m));
  Assert.Equal(150m, account.Balance);
solution: |
  public class Account
  {
      private decimal _balance;

      public decimal Balance => _balance;

      public void Deposit(decimal amount)
      {
          if (amount > 0)
              _balance += amount;
      }

      public bool Withdraw(decimal amount)
      {
          if (amount > _balance)
              return false;

          _balance -= amount;
          return true;
      }
  }
explain: |
  Поле закрыто, поэтому изменить баланс можно только через методы с проверками. Снаружи `Balance` только читается.
variants:
  - prompt: |
      Допишите класс: лимит задаётся в конструкторе и потом не меняется (`readonly`). `TryAdd` добавляет к `Used` количество и возвращает `true`, только если не превышен лимит; иначе ничего не меняет.
    starter: |
      public class Quota
      {
          private readonly int _limit;

          public int Used { get; private set; }

          public Quota(int limit)
          {
          }

          public bool TryAdd(int amount)
          {
          }
      }
    tests: |
      var quota = new Quota(10);
      Assert.True(quota.TryAdd(7));
      Assert.False(quota.TryAdd(4));
      Assert.Equal(7, quota.Used);
      Assert.True(quota.TryAdd(3));
      Assert.Equal(10, quota.Used);
    solution: |
      public class Quota
      {
          private readonly int _limit;

          public int Used { get; private set; }

          public Quota(int limit)
          {
              _limit = limit;
          }

          public bool TryAdd(int amount)
          {
              if (Used + amount > _limit)
                  return false;

              Used += amount;
              return true;
          }
      }
    explain: |
      `readonly`-поле присваивается в конструкторе и дальше защищено от изменений. `Used` читают все, а меняет только класс.
```

```quiz
id: static-readonly-fill
type: fill
prompt: Вставьте модификаторы для поля, которое одно на весь тип, вычисляется при запуске и не меняется.
code: |
  public ___ Guid InstanceId = Guid.NewGuid();
answer: static readonly
explain: |
  `static` — одно значение на тип, `readonly` — присвоить можно только при инициализации. `const` не подходит: значение не известно при компиляции.
```

::::

::::traps

- **Члены класса по умолчанию `private`, типы верхнего уровня — `internal`.**
- **`protected internal` — «или», `private protected` — «и».**
- **`const` вписывается в вызывающий код** — смена значения не видна без пересборки.
- **`const` — только для значений, известных при компиляции:** числа, строки, `bool`, `char`, `enum`.
- **`readonly` не делает объект неизменяемым** — только ссылку.
- **`sealed` запрещает наследование**, а не создание объектов.

::::

::::summary

```quiz
id: access-recall
type: recall
prompt: Перечислите модификаторы доступа C# и объясните разницу между const, readonly и static readonly.
answer: |
  `public` — всем; `private` — только типу; `protected` — типу и наследникам; `internal` — сборке; `protected internal` — сборке или наследникам; `private protected` — наследникам внутри сборки; `file` — файлу. По умолчанию члены класса `private`, типы верхнего уровня `internal`.
  Инкапсуляция: данные закрыты, наружу — методы и свойства, которые сохраняют объект в правильном состоянии.
  `const` — значение при компиляции, только простые типы, вписывается в вызывающий код. `readonly` — поле объекта, присваивается в объявлении или конструкторе; ссылка неизменна, а объект по ней — нет. `static readonly` — одно значение на тип, вычисляется при запуске; им заменяют `const` в публичных API.
  `sealed` запрещает наследование, `partial` делит класс на файлы, что нужно для сгенерированного кода.
```

::::

::::test

```quiz
id: test-top-level-default
type: choice
part: "Модификаторы доступа"
prompt: Какой доступ у класса верхнего уровня, если модификатор не указан?
options:
  - "internal"
  - "public"
  - "private"
  - "protected"
answer: 0
explain: |
  Типы верхнего уровня по умолчанию видны только внутри своей сборки.
```

```quiz
id: test-protected-internal
type: choice
part: "Модификаторы доступа"
prompt: Чем `protected internal` отличается от `private protected`?
options:
  - "protected internal — сборка ИЛИ наследники; private protected — наследники И только в этой сборке"
  - "Ничем, это синонимы"
  - "protected internal — уже, чем private protected"
  - "private protected разрешает доступ всем в сборке"
answer: 0
explain: |
  Первое расширяет доступ, объединяя два правила. Второе сужает, требуя оба условия.
```

```quiz
id: test-interface-members
type: choice
part: "Модификаторы доступа"
prompt: Какой доступ по умолчанию у членов интерфейса?
options:
  - "public"
  - "private"
  - "internal"
  - "protected"
answer: 0
explain: |
  Интерфейс — контракт для внешнего кода, поэтому его члены по умолчанию открыты.
```

```quiz
id: test-private-other-instance
type: choice
part: "Модификаторы доступа"
prompt: Может ли метод класса `Account` прочитать приватное поле другого объекта `Account`?
options:
  - "Да: private ограничивает доступ по типу, а не по объекту"
  - "Нет: private — только своё поле"
  - "Только через рефлексию"
  - "Только если поле readonly"
answer: 0
explain: |
  Доступ в C# проверяется по типу. Внутри `Account` видны приватные члены любого объекта `Account` — так часто пишут `Equals`.
```

```quiz
id: test-encapsulation-public-field
type: choice
part: "Инкапсуляция"
prompt: Чем плохо публичное поле `public decimal Balance;` в классе счёта?
options:
  - "Любой код может записать туда что угодно, и правила счёта не проверить"
  - "Публичные поля медленнее"
  - "Такое поле нельзя прочитать"
  - "Ничем"
answer: 0
explain: |
  Состоянием объекта начинает управлять внешний код. Закрытое поле с методами оставляет правила в одном месте.
```

```quiz
id: test-encapsulation-default
type: choice
part: "Инкапсуляция"
prompt: Какой доступ стоит давать членам класса по умолчанию?
options:
  - "Самый узкий, private, и открывать только нужное"
  - "public, чтобы потом не менять"
  - "internal всегда"
  - "protected, на случай наследования"
answer: 0
explain: |
  Открыть закрытое потом легко, а закрыть открытое трудно: на него уже опирается чужой код.
```

```quiz
id: test-const-baked
type: choice
part: "const, readonly и static readonly"
prompt: Библиотека поменяла `public const int Max = 100` на 200. Программа, собранная со старой версией, не пересобрана. Какое значение она увидит?
options:
  - "100: константа вписана в её код при компиляции"
  - "200: значение читается из библиотеки"
  - "0"
  - "Программа упадёт"
answer: 0
explain: |
  `const` подставляется в вызывающий код. С `static readonly` программа прочитала бы новое значение из библиотеки.
```

```quiz
id: test-readonly-where
type: choice
part: "const, readonly и static readonly"
prompt: Где можно присвоить значение `readonly`-полю?
options:
  - "В объявлении поля или в конструкторе"
  - "В любом методе класса"
  - "Только в объявлении"
  - "Нигде, оно всегда равно значению по умолчанию"
answer: 0
explain: |
  После завершения конструктора `readonly`-поле больше не меняется.
```

```quiz
id: test-const-types
type: multi
part: "const, readonly и static readonly"
prompt: Какие объявления допустимы?
options:
  - "`const int Max = 10;`"
  - "`const string Name = \"app\";`"
  - "`const int[] Values = { 1, 2 };`"
  - "`const double Pi = 3.14;`"
  - "`const DateTime Start = DateTime.Today;`"
answer: [0, 1, 3]
explain: |
  Константой могут быть числа, `bool`, `char`, `string` и перечисления со значением, известным при компиляции. Массив и `DateTime` — нет.
```

```quiz
id: test-sealed-error
type: find-bug
part: "sealed и partial"
prompt: Код не компилируется. В какой строке ошибка?
code: |
  sealed class Logger
  {
      public void Write(string text) => Console.WriteLine(text);
  }

  class FileLogger : Logger
  {
  }
answer: [1, 6]
explain: |
  От `sealed`-класса наследоваться нельзя. Создавать объекты `Logger` и вызывать его методы — можно.
```

```quiz
id: test-partial-use
type: choice
part: "sealed и partial"
prompt: Для чего чаще всего используют partial-классы?
options:
  - "Чтобы сгенерированный код и код программиста лежали в разных файлах одного класса"
  - "Чтобы скрыть класс от других сборок"
  - "Чтобы запретить наследование"
  - "Чтобы класс загружался по частям во время выполнения"
answer: 0
explain: |
  Части собирает компилятор в один тип. Во время выполнения это обычный класс.
```

```quiz
id: test-sealed-devirtualize
type: choice
part: "sealed и partial"
level: middle
prompt: Почему sealed-классы могут работать быстрее?
options:
  - "JIT знает, что наследников нет, и заменяет виртуальные вызовы прямыми"
  - "Их объекты меньше по размеру"
  - "Они хранятся в стеке"
  - "Сборщик мусора их не проверяет"
answer: 0
explain: |
  Девиртуализация убирает поиск метода в таблице и открывает путь к встраиванию (inlining).
```

::::
