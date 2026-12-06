---
id: csharp.exceptions.exceptions
title: Исключения
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 1
requires: [csharp.delegates.linq-operators]
quickCheck: [catch-order, finally-return, rethrow, filter-when]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-exception
type: output
prompt: Что выведет код?
code: |
  try
  {
      Console.Write("1 ");
      int[] numbers = [10, 20];
      Console.Write(numbers[5]);
      Console.Write("2 ");
  }
  catch (IndexOutOfRangeException)
  {
      Console.Write("3 ");
  }
  Console.Write("4");
answer: "1 3 4"
explain: |
  Обращение к `numbers[5]` бросает `IndexOutOfRangeException`. Остаток блока `try` пропускается — `2` не выводится, — управление переходит в подходящий `catch`, а после него программа идёт дальше.
variants:
  - code: |
      try
      {
          Console.Write("1 ");
          string? name = null;
          Console.Write(name!.Length);
          Console.Write("2 ");
      }
      catch (NullReferenceException)
      {
          Console.Write("3 ");
      }
      Console.Write("4");
    explain: |
      `name` равно `null`, обращение к `Length` бросает `NullReferenceException` (оператор `!` только убирает предупреждение компилятора). Остаток `try` пропускается, выполняется `catch`, затем код после него.
```

::::

::::part Что такое исключение и try/catch

**Исключение** — это способ сообщить, что метод **не может выполнить свою работу**: индекс за границей массива, файла нет, строка не похожа на число, аргумент `null`. Вместо того чтобы вернуть «странное» значение, метод **бросает** объект-исключение, и обычный ход программы прерывается.

Исключение — обычный объект класса-наследника `System.Exception`. Самое полезное в нём:

| Свойство | Что в нём |
|---|---|
| `Message` | текст ошибки для человека |
| `StackTrace` | цепочка вызовов, где исключение возникло |
| `InnerException` | исходное исключение, если это обёртка |

Код, который может бросить исключение, помещают в блок `try`, а реакцию на ошибку — в блок `catch`:

```csharp
try
{
    int age = int.Parse(input);    // может бросить FormatException
    Console.WriteLine($"Возраст: {age}");
}
catch (FormatException e)
{
    Console.WriteLine($"Не число: {e.Message}");
}
```

Как это работает:

1. Пока исключения нет, `try` выполняется целиком, а `catch` пропускается.
2. Как только где-то внутри `try` — даже глубоко во вложенных вызовах — брошено исключение, остаток кода **не выполняется**.
3. Среда ищет ближайший подходящий `catch`: сначала в текущем методе, потом в том, кто его вызвал, и так далее вверх по стеку вызовов. Это называют **раскруткой стека**.
4. Найденный `catch` выполняется, и программа продолжается **после** него. Если подходящего `catch` нет нигде, программа завершается с сообщением об ошибке и стеком вызовов.

![Раскрутка стека](exception-unwinding.svg "Исключение из Parse проходит через Load, где нет подходящего catch, и попадает в catch метода Main; код после места ошибки не выполняется")

**`catch` подходит, если исключение — указанного типа или его наследник.** Исключения образуют иерархию:

```text
Exception
├─ SystemException
│  ├─ ArgumentException
│  │  ├─ ArgumentNullException
│  │  └─ ArgumentOutOfRangeException
│  ├─ InvalidOperationException
│  ├─ FormatException
│  ├─ NullReferenceException
│  ├─ IndexOutOfRangeException
│  ├─ KeyNotFoundException
│  └─ ArithmeticException
│     ├─ DivideByZeroException
│     └─ OverflowException
└─ IOException
   └─ FileNotFoundException
```

Поэтому `catch (ArgumentException)` ловит и `ArgumentNullException`, а `catch (Exception)` — вообще всё.

**Несколько `catch` проверяются сверху вниз, выполняется первый подходящий.** Значит, частные типы пишут выше общих. Если общий тип стоит раньше частного, частный `catch` никогда бы не сработал — компилятор считает это ошибкой:

```csharp
try { Load(); }
catch (FileNotFoundException) { Console.WriteLine("Нет файла"); }   // частный — первым
catch (IOException) { Console.WriteLine("Ошибка ввода-вывода"); }   // общий — после
```

Имя переменной в `catch` можно не писать, если объект исключения не нужен: `catch (FormatException)`.

```quiz
id: catch-order
type: find-bug
prompt: В какой строке ошибка компиляции?
code: |
  try
  {
      var text = File.ReadAllText("data.txt");
      Console.WriteLine(text);
  }
  catch (IOException)
  {
      Console.WriteLine("Ошибка ввода-вывода");
  }
  catch (FileNotFoundException)
  {
      Console.WriteLine("Нет файла");
  }
answer: [6, 10]
explain: |
  `FileNotFoundException` — наследник `IOException`, поэтому его уже поймает `catch` выше, и второй `catch` недостижим. Компилятор запрещает такой порядок: частный тип нужно ставить раньше общего.
variants:
  - code: |
      try
      {
          int value = int.Parse(Console.ReadLine()!);
          Console.WriteLine(100 / value);
      }
      catch (ArithmeticException)
      {
          Console.WriteLine("Ошибка в вычислении");
      }
      catch (DivideByZeroException)
      {
          Console.WriteLine("Деление на ноль");
      }
    answer: [6, 10]
    explain: |
      `DivideByZeroException` — наследник `ArithmeticException`. Его уже поймает `catch` выше, второй `catch` никогда не сработает, и компилятор это запрещает. Частный тип ставят раньше общего.
```

```quiz
id: catch-nested
type: output
prompt: Что выведет код?
code: |
  try
  {
      Load();
      Console.Write("после ");
  }
  catch (FormatException)
  {
      Console.Write("поймано ");
  }
  Console.Write("конец");

  static void Load()
  {
      Console.Write("начало ");
      int.Parse("abc");
      Console.Write("загружено ");
  }
answer: "начало поймано конец"
explain: |
  `int.Parse("abc")` бросает `FormatException`. В `Load` нет `catch`, поэтому остаток `Load` пропускается, исключение выходит к вызвавшему коду, и остаток `try` тоже пропускается. Срабатывает `catch`, затем выполняется код после него.
variants:
  - code: |
      try
      {
          Load();
          Console.Write("после ");
      }
      catch (FormatException)
      {
          Console.Write("поймано ");
      }
      Console.Write("конец");

      static void Load()
      {
          Console.Write("начало ");
          try
          {
              int.Parse("abc");
          }
          catch (FormatException)
          {
              Console.Write("внутри ");
          }
          Console.Write("загружено ");
      }
    answer: "начало внутри загружено после конец"
    explain: |
      Исключение поймано прямо в `Load`, поэтому `Load` продолжает работу после своего `catch` и завершается обычно. Внешний `catch` не срабатывает.
```

```quiz
id: catch-base
type: choice
prompt: Метод бросает ArgumentNullException. Какой из блоков catch его НЕ поймает?
options:
  - "catch (ArgumentException)"
  - "catch (Exception)"
  - "catch (ArgumentOutOfRangeException)"
  - "catch (SystemException)"
answer: 2
explain: |
  `catch` ловит указанный тип и его наследников. `ArgumentNullException` — наследник `ArgumentException`, `SystemException` и `Exception`, но не `ArgumentOutOfRangeException`: это соседний класс в иерархии.
```

::::

::::part finally и порядок выполнения

Блок `finally` выполняется **всегда**, когда управление покидает `try`: после обычного завершения, после `return`, `break` или `continue` внутри `try` и после исключения — пойманного или нет. В нём освобождают то, что взяли: закрывают файл, соединение, снимают блокировку.

```csharp
var file = File.OpenRead("data.txt");
try
{
    Process(file);       // может бросить исключение
}
finally
{
    file.Dispose();      // закроется в любом случае
}
```

`try` можно писать с `catch`, с `finally` или с обоими сразу. Порядок такой: сначала `try`; если было исключение и есть подходящий `catch` — он; в конце — `finally`.

```csharp
try
{
    Console.Write("A");
    throw new InvalidOperationException();
}
catch (InvalidOperationException)
{
    Console.Write("B");
}
finally
{
    Console.Write("C");
}
// выведет ABC
```

Если подходящего `catch` в этом методе нет, `finally` всё равно выполнится, и только потом исключение пойдёт дальше вверх по стеку.

**`return` внутри `try` не отменяет `finally`.** Значение для возврата вычисляется в момент `return`, затем выполняется `finally`, и только после этого метод возвращает управление.

```csharp
static int Get()
{
    try
    {
        return 1;
    }
    finally
    {
        Console.Write("finally ");   // напечатается до того, как вызвавший код получит 1
    }
}
```

На практике `try/finally` для освобождения ресурсов почти всегда заменяет инструкция `using` — она разворачивается именно в такой код. О ней — в следующей теме.

```quiz
id: finally-return
type: output
prompt: Что выведет код?
code: |
  Console.Write(Get());

  static string Get()
  {
      try
      {
          Console.Write("try ");
          return "результат";
      }
      finally
      {
          Console.Write("finally ");
      }
  }
answer: "try finally результат"
explain: |
  `return` запоминает значение, затем выполняется `finally`, и только потом метод возвращает строку, которую печатает `Console.Write` снаружи.
variants:
  - code: |
      for (int i = 0; i < 3; i++)
      {
          try
          {
              if (i == 1)
                  continue;
              Console.Write(i);
          }
          finally
          {
              Console.Write("f ");
          }
      }
    answer: "0f f 2f"
    explain: |
      `finally` выполняется при любом выходе из `try`, в том числе по `continue`. На итерации 1 число не печатается, но `f` — да.
```

```quiz
id: finally-uncaught
type: output
prompt: Что выведет код?
code: |
  try
  {
      Work();
  }
  catch (InvalidOperationException)
  {
      Console.Write("C ");
  }

  static void Work()
  {
      try
      {
          Console.Write("A ");
          throw new InvalidOperationException();
      }
      finally
      {
          Console.Write("B ");
      }
  }
answer: "A B C"
explain: |
  В `Work` нет `catch`, но `finally` выполняется до того, как исключение уйдёт вверх по стеку. Потом исключение ловит `catch` снаружи.
variants:
  - code: |
      try
      {
          Work();
      }
      catch (ArgumentException)
      {
          Console.Write("C ");
      }
      finally
      {
          Console.Write("D ");
      }

      static void Work()
      {
          try
          {
              Console.Write("A ");
              throw new ArgumentNullException("name");
          }
          finally
          {
              Console.Write("B ");
          }
      }
    answer: "A B C D"
    explain: |
      Сначала `finally` внутри `Work`, затем внешний `catch` — `ArgumentNullException` наследует `ArgumentException`, — и в конце внешний `finally`.
```

:::level middle

**Что вернёт метод, если `finally` меняет переменную?** `return x;` копирует значение в момент `return`. Изменение `x` в `finally` на результат уже не влияет — для значимых типов. Для ссылочного типа копируется ссылка, поэтому изменения **объекта** через неё видны вызвавшему.

```csharp
static int Get()
{
    int x = 1;
    try { return x; }      // к возврату приготовлено значение 1
    finally { x = 2; }     // на результат не влияет
}
// Get() вернёт 1
```

Писать `return` в самом `finally` нельзя — это ошибка компиляции. А если `finally` сам бросит исключение, оно заменит исходное, и исходное потеряется. Поэтому код в `finally` должен быть простым и надёжным.

```quiz
id: finally-value
type: output
level: middle
prompt: Что выведет код?
code: |
  Console.Write(Get());

  static int Get()
  {
      int x = 1;
      try
      {
          x = 5;
          return x;
      }
      finally
      {
          x = 10;
      }
  }
answer: "5"
explain: |
  `return x;` запоминает значение 5. Присваивание в `finally` меняет локальную переменную, но не приготовленный результат.
variants:
  - code: |
      Console.Write(string.Join(",", Get()));

      static List<int> Get()
      {
          var list = new List<int> { 1 };
          try
          {
              return list;
          }
          finally
          {
              list.Add(2);
          }
      }
    answer: "1,2"
    explain: |
      `return list;` запоминает ссылку на список. `finally` меняет сам объект через ту же ссылку, поэтому вызвавший код видит оба элемента.
```

:::

::::

::::part Бросаем свои: throw, повторный throw и свои классы

Исключение бросают оператором `throw` с новым объектом:

```csharp
public void Withdraw(decimal amount)
{
    if (amount <= 0)
        throw new ArgumentOutOfRangeException(nameof(amount), "Сумма должна быть больше нуля");
    if (amount > Balance)
        throw new InvalidOperationException("Недостаточно средств");

    Balance -= amount;
}
```

Какой тип выбрать — договорённость, которую ждут от вас на работе и на собеседовании:

- `ArgumentNullException` — аргумент равен `null`, а так нельзя;
- `ArgumentOutOfRangeException` — аргумент вне допустимого диапазона;
- `ArgumentException` — аргумент неверен по-другому: пустая строка, плохой формат;
- `InvalidOperationException` — аргументы в порядке, но объект сейчас в неподходящем состоянии;
- `NotSupportedException` — операция не поддерживается вовсе.

Проверки аргументов в начале метода называют **guard clauses**. Для частых случаев есть готовые методы:

```csharp
ArgumentNullException.ThrowIfNull(customer);              // null → ArgumentNullException
ArgumentException.ThrowIfNullOrEmpty(name);               // null или "" → исключение
ArgumentOutOfRangeException.ThrowIfNegative(count);       // count < 0 → ArgumentOutOfRangeException
```

Имя параметра они подставляют сами. В ручных проверках имя пишут через `nameof(amount)`, а не строкой: при переименовании параметра `nameof` переименуется вместе с ним.

**Повторный бросок: `throw;` против `throw ex;`.** Иногда исключение нужно поймать, что-то сделать (записать в лог) и отпустить дальше:

```csharp
try
{
    Save(order);
}
catch (Exception ex)
{
    logger.LogError(ex, "Не удалось сохранить заказ");
    throw;       // то же исключение летит дальше со всем стеком вызовов
}
```

`throw;` без аргумента повторно бросает **то же** исключение, и его `StackTrace` по-прежнему указывает на место, где ошибка возникла. А `throw ex;` бросает объект заново, и стек начинается со строки `throw ex` — место настоящей ошибки теряется, искать её становится намного труднее. Поэтому для повторного броска пишут только `throw;`.

**Обёртка.** Если нужно сообщить об ошибке на уровне своей задачи, исходное исключение передают как `InnerException`, чтобы не потерять причину:

```csharp
catch (IOException ex)
{
    throw new ConfigException($"Не удалось прочитать настройки из {path}", ex);
}
```

**Свои классы исключений** нужны, когда вызывающему коду важно отличать вашу ошибку от остальных и обрабатывать её отдельно. Класс наследуют от `Exception` и называют с окончанием `Exception`:

```csharp
public class ConfigException : Exception
{
    public ConfigException(string message) : base(message) { }

    public ConfigException(string message, Exception inner) : base(message, inner) { }
}
```

В исключение можно добавить свойства с подробностями — например, `OrderId` у `OrderNotFoundException`. Но не плодите свой класс там, где подходит стандартный: на неверный аргумент — `ArgumentException`, на неподходящее состояние — `InvalidOperationException`.

```quiz
id: rethrow
type: choice
prompt: В блоке catch нужно записать ошибку в лог и передать исключение дальше. Чем throw; лучше, чем throw ex;?
options:
  - "throw; сохраняет исходный стек вызовов, а throw ex; начинает его заново с этой строки"
  - "throw ex; не компилируется внутри catch"
  - "throw; бросает новое исключение того же типа, а throw ex; — то же самое"
  - "Разницы нет, это два способа записать одно и то же"
answer: 0
explain: |
  После `throw ex;` `StackTrace` указывает на строку повторного броска, и место, где ошибка возникла на самом деле, теряется. `throw;` повторно бросает то же исключение, не трогая его стек.
variants:
  - prompt: Что произойдёт со StackTrace исключения, если в catch написать throw ex; вместо throw;?
    options:
      - "Стек начнётся со строки throw ex;, место исходной ошибки потеряется"
      - "Стек не изменится"
      - "В стек добавится строка throw ex;, остальное сохранится"
      - "StackTrace станет null"
    answer: 0
    explain: |
      `throw ex;` бросает объект заново, и стек вызовов записывается с этого места. Чтобы сохранить исходный стек, пишут `throw;`.
```

```quiz
id: exception-choice
type: choice
prompt: Метод Start() у объекта Download вызвали второй раз, когда загрузка уже идёт. Какое исключение уместно бросить?
options:
  - "InvalidOperationException"
  - "ArgumentException"
  - "NullReferenceException"
  - "FormatException"
answer: 0
explain: |
  Аргументов у метода нет, дело в состоянии объекта: сейчас операция недопустима. Для этого случая и предназначено `InvalidOperationException`. `NullReferenceException` сам код не бросает — его бросает среда при обращении через `null`.
variants:
  - prompt: Метод SetDiscount(int percent) получил percent = 150, а допустимы значения от 0 до 100. Какое исключение уместно бросить?
    options:
      - "ArgumentOutOfRangeException"
      - "InvalidOperationException"
      - "OverflowException"
      - "IndexOutOfRangeException"
    answer: 0
    explain: |
      Неверен аргумент, и неверен именно диапазоном — это `ArgumentOutOfRangeException`. `IndexOutOfRangeException` бросает среда при выходе за границы массива, а `OverflowException` — при переполнении в `checked`-арифметике.
```

```quiz
id: custom-exception
type: find-bug
prompt: Класс исключения задуман так, чтобы сохранять причину ошибки. В какой строке ошибка — причина теряется?
code: |
  public class ImportException : Exception
  {
      public ImportException(string message, Exception inner)
          : base(message)
      {
      }
  }
answer: 4
explain: |
  Конструктор принимает `inner`, но не передаёт его базовому классу, поэтому `InnerException` останется `null`. Нужно `: base(message, inner)`.
```

::::

::::part Когда ловить: фильтры when и правила

Ловить исключение имеет смысл, только если вы можете **что-то с ним сделать**: повторить попытку, показать понятное сообщение, вернуть запасное значение, записать в лог и продолжить работу с другими данными. Если сделать нечего — не ловите: пусть исключение дойдёт до места, где о нём знают, что делать.

**Пустой `catch` — одна из худших ошибок.** Он молча прячет любую проблему, и программа продолжает работать с неверными данными:

```csharp
try { SaveOrder(order); }
catch (Exception) { }     // заказ не сохранился, но никто об этом не узнает
```

Правила, которых ждут на работе:

- Ловите **конкретные** типы, а не `Exception`, если только это не «верхний уровень» — обработчик запроса в веб-приложении, цикл обработки сообщений, `Main`. Там ловят всё, пишут в лог и отвечают ошибкой.
- **Не управляйте исключениями обычным ходом программы.** Ожидаемая ситуация — не исключение. Пользователь ввёл не число — это нормально, проверяйте `int.TryParse`, а не ловите `FormatException`. Ключа может не быть в словаре — `TryGetValue`, а не `catch (KeyNotFoundException)`. Бросить и поймать исключение заметно дороже, чем проверить условие.
- Не ловите исключения, которые означают ошибку в **вашем** коде: `NullReferenceException`, `IndexOutOfRangeException`. Их исправляют, а не перехватывают.

**Фильтр `when`** уточняет, когда `catch` срабатывает: кроме типа проверяется условие.

```csharp
try
{
    await client.GetStringAsync(url);
}
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    Console.WriteLine("Страница не найдена");      // только 404
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Ошибка сети: {ex.Message}");  // все остальные
}
```

Если условие ложно, этот `catch` пропускается, как будто тип не подошёл, и проверяются следующие. Это лучше, чем поймать исключение и внутри `catch` бросить его снова: исключение вообще не перехватывается, и стек вызовов остаётся нетронутым.

```quiz
id: filter-when
type: output
prompt: Что выведет код?
code: |
  foreach (var code in new[] { 404, 500 })
  {
      try
      {
          throw new RequestException(code);
      }
      catch (RequestException e) when (e.Code == 404)
      {
          Console.Write("нет ");
      }
      catch (RequestException e)
      {
          Console.Write($"ошибка{e.Code} ");
      }
  }

  public class RequestException(int code) : Exception($"Код {code}")
  {
      public int Code { get; } = code;
  }
answer: "нет ошибка500"
explain: |
  Для кода 404 условие фильтра истинно — срабатывает первый `catch`. Для 500 условие ложно, первый `catch` пропускается, и исключение ловит второй.
variants:
  - code: |
      foreach (var code in new[] { 500, 404 })
      {
          try
          {
              throw new RequestException(code);
          }
          catch (RequestException e) when (e.Code >= 500)
          {
              Console.Write("сервер ");
          }
          catch (RequestException e) when (e.Code >= 400)
          {
              Console.Write("клиент ");
          }
      }

      public class RequestException(int code) : Exception($"Код {code}")
      {
          public int Code { get; } = code;
      }
    answer: "сервер клиент"
    explain: |
      Для 500 подходит первый фильтр. Для 404 первый фильтр ложен, а второй истинен.
```

```quiz
id: parse-vs-catch
type: choice
prompt: Пользователь вводит количество товара в текстовое поле. Как правильнее обработать ввод, который не является числом?
options:
  - "Проверить int.TryParse и показать подсказку, если вернулось false"
  - "Вызвать int.Parse и поймать FormatException"
  - "Вызвать int.Parse и поймать Exception"
  - "Вызвать int.Parse без обработки: пусть программа упадёт"
answer: 0
explain: |
  Неверный ввод — ожидаемая ситуация, а не исключительная. `TryParse` проверяет её без исключения: это и понятнее, и дешевле. Ловить `Exception` вдобавок спрятало бы любые другие ошибки.
```

```quiz
id: empty-catch
type: multi
prompt: Какие блоки catch — плохая практика?
options:
  - "catch (Exception) { } — пустой, ловит всё"
  - "catch (NullReferenceException) { return 0; } — вместо проверки на null"
  - "catch (Exception ex) { logger.LogError(ex, \"...\"); throw; } — лог и повторный бросок"
  - "catch (FileNotFoundException) { return DefaultSettings; } — запасные настройки, если файла нет"
answer: [0, 1]
explain: |
  Пустой `catch` молча прячет ошибки. `NullReferenceException` означает ошибку в коде: проверьте на `null`, а не перехватывайте. Лог с `throw;` ничего не прячет, а запасные настройки при отсутствии файла — осмысленная реакция на конкретную ситуацию.
```

:::level middle

**Почему фильтр лучше, чем `catch` с повторным броском.** Пока проверяются фильтры, стек ещё не раскручен: если ни один `catch` не подошёл, исключение уходит дальше, а отладчик и дамп процесса видят состояние программы ровно в момент ошибки. Фильтр можно использовать и для логирования без перехвата: `catch (Exception ex) when (Log(ex))`, где `Log` пишет в журнал и возвращает `false`, — исключение записано, но не поймано.

**Сколько стоит исключение.** Бросок собирает стек вызовов, а поиск обработчика проходит по всем кадрам стека — это тысячи раз дороже обычной проверки `if`. Для редких ошибок это неважно, но в горячем цикле или при разборе миллионов строк исключения как «обычный ответ» заметно тормозят. Отсюда пара методов `Parse` / `TryParse`: первый для данных, которые обязаны быть верными, второй для данных, которые могут быть неверными.

:::

::::

::::practice

```quiz
id: account-task
type: code
lang: csharp
prompt: |
  Допишите метод `Withdraw`. Если `amount` меньше или равен нулю, он бросает `ArgumentOutOfRangeException`. Если `amount` больше `Balance`, бросает `InvalidOperationException`, и баланс не меняется. Иначе уменьшает `Balance` на `amount`.
starter: |
  public class Account
  {
      public decimal Balance { get; private set; }

      public Account(decimal balance) => Balance = balance;

      public void Withdraw(decimal amount)
      {
      }
  }
tests: |
  var a = new Account(100);
  a.Withdraw(30);
  Assert.Equal(70m, a.Balance);
  Assert.Throws<ArgumentOutOfRangeException>(() => a.Withdraw(0));
  Assert.Throws<ArgumentOutOfRangeException>(() => a.Withdraw(-5));
  Assert.Throws<InvalidOperationException>(() => a.Withdraw(71));
  Assert.Equal(70m, a.Balance);
  a.Withdraw(70);
  Assert.Equal(0m, a.Balance);
solution: |
  public class Account
  {
      public decimal Balance { get; private set; }

      public Account(decimal balance) => Balance = balance;

      public void Withdraw(decimal amount)
      {
          if (amount <= 0)
              throw new ArgumentOutOfRangeException(nameof(amount), "Сумма должна быть больше нуля");
          if (amount > Balance)
              throw new InvalidOperationException("Недостаточно средств");

          Balance -= amount;
      }
  }
explain: |
  Сначала проверки, потом изменение: если проверка не прошла, метод выходит через исключение, и баланс не трогается. Неверный аргумент — `ArgumentOutOfRangeException`, нехватка денег — состояние счёта, а не аргумент, поэтому `InvalidOperationException`.
variants:
  - prompt: |
      Допишите метод `Take`. Если `count` меньше или равен нулю, он бросает `ArgumentOutOfRangeException`. Если на складе меньше `count` штук, бросает `InvalidOperationException`, и остаток не меняется. Иначе уменьшает `Count` на `count`.
    starter: |
      public class Stock
      {
          public int Count { get; private set; }

          public Stock(int count) => Count = count;

          public void Take(int count)
          {
          }
      }
    tests: |
      var s = new Stock(10);
      s.Take(4);
      Assert.Equal(6, s.Count);
      Assert.Throws<ArgumentOutOfRangeException>(() => s.Take(0));
      Assert.Throws<ArgumentOutOfRangeException>(() => s.Take(-1));
      Assert.Throws<InvalidOperationException>(() => s.Take(7));
      Assert.Equal(6, s.Count);
      s.Take(6);
      Assert.Equal(0, s.Count);
    solution: |
      public class Stock
      {
          public int Count { get; private set; }

          public Stock(int count) => Count = count;

          public void Take(int count)
          {
              ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
              if (count > Count)
                  throw new InvalidOperationException("Недостаточно товара");

              Count -= count;
          }
      }
    explain: |
      `ThrowIfNegativeOrZero` — готовая проверка аргумента, она сама подставит имя параметра. Нехватка товара — состояние склада, поэтому `InvalidOperationException`. Проверки стоят до изменения, и при ошибке остаток не меняется.
```

```quiz
id: import-task
type: code
lang: csharp
prompt: |
  Допишите метод `SumValid`: он складывает числа из строк `lines`, разбирая каждую через `int.Parse`. Строки, которые не являются числом, пропускаются, а их номера (с нуля) добавляются в список `Skipped`. Ловите только `FormatException`.
starter: |
  public class Importer
  {
      public List<int> Skipped { get; } = new();

      public int SumValid(string[] lines)
      {
      }
  }
tests: |
  var i = new Importer();
  Assert.Equal(60, i.SumValid(new[] { "10", "abc", "20", "", "30" }));
  Assert.Equal(new List<int> { 1, 3 }, i.Skipped);
  var j = new Importer();
  Assert.Equal(0, j.SumValid(new string[0]));
  Assert.Equal(new List<int>(), j.Skipped);
  var k = new Importer();
  Assert.Equal(-5, k.SumValid(new[] { "-5", "x" }));
  Assert.Equal(new List<int> { 1 }, k.Skipped);
solution: |
  public class Importer
  {
      public List<int> Skipped { get; } = new();

      public int SumValid(string[] lines)
      {
          int sum = 0;
          for (int i = 0; i < lines.Length; i++)
          {
              try
              {
                  sum += int.Parse(lines[i]);
              }
              catch (FormatException)
              {
                  Skipped.Add(i);
              }
          }

          return sum;
      }
  }
explain: |
  `try` стоит внутри цикла: исключение в одной строке прерывает только её разбор, и цикл идёт дальше. Если обернуть в `try` весь цикл, первая же плохая строка остановит обработку остальных. В реальном коде здесь уместнее `int.TryParse` — задача тренирует, где ставить `try`.
variants:
  - prompt: |
      Допишите метод `ParseAll`: он возвращает список чисел, разобранных из строк `items` через `int.Parse`, в том же порядке. Строки, которые не являются числом, пропускаются, а сами эти строки добавляются в список `Rejected`. Ловите только `FormatException`.
    starter: |
      public class Parser
      {
          public List<string> Rejected { get; } = new();

          public List<int> ParseAll(string[] items)
          {
          }
      }
    tests: |
      var p = new Parser();
      Assert.Equal(new List<int> { 1, 3 }, p.ParseAll(new[] { "1", "два", "3" }));
      Assert.Equal(new List<string> { "два" }, p.Rejected);
      var q = new Parser();
      Assert.Equal(new List<int>(), q.ParseAll(new[] { "a", "b" }));
      Assert.Equal(new List<string> { "a", "b" }, q.Rejected);
    solution: |
      public class Parser
      {
          public List<string> Rejected { get; } = new();

          public List<int> ParseAll(string[] items)
          {
              var result = new List<int>();
              foreach (var item in items)
              {
                  try
                  {
                      result.Add(int.Parse(item));
                  }
                  catch (FormatException)
                  {
                      Rejected.Add(item);
                  }
              }

              return result;
          }
      }
    explain: |
      `try` внутри цикла: ошибка разбора одной строки не останавливает остальные. В реальном коде уместнее `int.TryParse` — задача тренирует, где ставить `try`.
```

::::

::::traps

- **Частный `catch` — выше общего.** Наоборот компилятор не соберёт: частный блок был бы недостижим.
- **`finally` выполняется всегда**, даже после `return` и `continue`. `return` в `finally` запрещён.
- **`throw ex;` теряет стек вызовов.** Для повторного броска — только `throw;`.
- **Пустой `catch` прячет ошибки.** Ловите то, с чем можете что-то сделать.
- **Ожидаемая ситуация — не исключение.** `TryParse`, `TryGetValue` и проверка на `null` вместо перехвата.
- **Обёртка без `inner` теряет причину.** Передавайте исходное исключение в конструктор.

::::

::::summary

```quiz
id: exceptions-recall
type: recall
prompt: Как работают try, catch и finally, как правильно бросать и повторно бросать исключения и когда их стоит ловить?
answer: |
  **Механика:** исключение — объект-наследник `Exception` (`Message`, `StackTrace`, `InnerException`). После броска остаток `try` пропускается, среда ищет подходящий `catch` вверх по стеку вызовов (раскрутка стека); не нашла — программа завершается. `catch` ловит указанный тип и его наследников, блоки проверяются сверху вниз, поэтому частные пишут выше общих. `finally` выполняется при любом выходе из `try` — для освобождения ресурсов.
  **Бросать:** неверный аргумент — `ArgumentNullException` / `ArgumentOutOfRangeException` / `ArgumentException` (guard clauses, `ThrowIfNull`, `nameof`); неподходящее состояние объекта — `InvalidOperationException`. Свой класс — наследник `Exception` с окончанием `Exception`, когда его нужно обрабатывать отдельно. Обёртка передаёт исходное исключение как `inner`.
  **Повторно:** `throw;` сохраняет стек, `throw ex;` его теряет.
  **Ловить:** только то, с чем можно что-то сделать; конкретные типы; `Exception` — только на верхнем уровне с логом. Не пустой `catch`, не исключения вместо проверок (`TryParse`, `TryGetValue`), не перехват `NullReferenceException`. Фильтр `when` добавляет условие, не раскручивая стек, если оно ложно.
```

::::

::::test

```quiz
id: test-try-skip
type: output
part: "Что такое исключение и try/catch"
prompt: Что выведет код?
code: |
  try
  {
      Console.Write("A");
      var map = new Dictionary<string, int>();
      Console.Write(map["x"]);
      Console.Write("B");
  }
  catch (KeyNotFoundException)
  {
      Console.Write("C");
  }
  Console.Write("D");
answer: "ACD"
explain: |
  Индексатор словаря бросает `KeyNotFoundException`, если ключа нет. Остаток `try` пропускается, выполняется `catch`, затем код после него.
variants:
  - code: |
      try
      {
          Console.Write("A");
          object value = "текст";
          int number = (int)value;
          Console.Write("B");
      }
      catch (InvalidCastException)
      {
          Console.Write("C");
      }
      Console.Write("D");
    explain: |
      Распаковка строки в `int` бросает `InvalidCastException`. Остаток `try` пропускается, выполняется `catch`, затем код после него.
```

```quiz
id: test-first-catch
type: output
part: "Что такое исключение и try/catch"
prompt: Что выведет код?
code: |
  try
  {
      throw new ArgumentNullException("name");
  }
  catch (ArgumentNullException)
  {
      Console.Write("null ");
  }
  catch (ArgumentException)
  {
      Console.Write("аргумент ");
  }
  catch (Exception)
  {
      Console.Write("любое ");
  }
answer: "null"
explain: |
  Блоки проверяются сверху вниз, и выполняется только первый подходящий. Остальные пропускаются, даже если тоже подошли бы.
variants:
  - code: |
      try
      {
          throw new ArgumentOutOfRangeException("count");
      }
      catch (ArgumentNullException)
      {
          Console.Write("null ");
      }
      catch (ArgumentException)
      {
          Console.Write("аргумент ");
      }
      catch (Exception)
      {
          Console.Write("любое ");
      }
    answer: "аргумент"
    explain: |
      `ArgumentOutOfRangeException` не наследует `ArgumentNullException`, поэтому первый блок не подходит. Второй подходит — это базовый класс. Третий уже не проверяется.
```

```quiz
id: test-unwinding
type: choice
part: "Что такое исключение и try/catch"
prompt: Main вызывает A, A вызывает B, в B брошено исключение. catch есть только в Main. Что произойдёт?
options:
  - "Остаток B и остаток A не выполнятся, сработает catch в Main"
  - "Остаток B не выполнится, A продолжит работу после вызова B"
  - "Программа завершится, потому что в B нет catch"
  - "Исключение потеряется, потому что A его не обработал"
answer: 0
explain: |
  Среда ищет обработчик вверх по стеку вызовов: в B, затем в A, затем в Main. Код в методах, через которые прошло исключение, после места вызова не выполняется.
```

```quiz
id: test-catch-all
type: choice
part: "Что такое исключение и try/catch"
prompt: Почему catch (Exception) ловит любое исключение?
options:
  - "Все исключения — наследники класса Exception, а catch ловит тип и его наследников"
  - "Компилятор особым образом обрабатывает имя Exception"
  - "catch (Exception) срабатывает, только если другие catch не подошли"
  - "Exception — интерфейс, который реализуют все исключения"
answer: 0
explain: |
  `Exception` — корень иерархии исключений, а `catch` подходит для указанного типа и всех его наследников.
```

```quiz
id: test-finally-order
type: output
part: "finally и порядок выполнения"
prompt: Что выведет код?
code: |
  try
  {
      Console.Write("1");
  }
  catch (Exception)
  {
      Console.Write("2");
  }
  finally
  {
      Console.Write("3");
  }
  Console.Write("4");
answer: "134"
explain: |
  Исключения не было, поэтому `catch` пропускается. `finally` выполняется в любом случае, затем код после блока.
variants:
  - code: |
      try
      {
          Console.Write("1");
          throw new Exception();
      }
      catch (Exception)
      {
          Console.Write("2");
      }
      finally
      {
          Console.Write("3");
      }
      Console.Write("4");
    answer: "1234"
    explain: |
      Исключение ловит `catch`, затем выполняется `finally`, затем код после блока.
```

```quiz
id: test-finally-purpose
type: choice
part: "finally и порядок выполнения"
prompt: Для чего обычно используют блок finally?
options:
  - "Чтобы освободить ресурс — закрыть файл или соединение — при любом исходе"
  - "Чтобы поймать исключения, которые не поймали блоки catch"
  - "Чтобы выполнить код, только если исключения не было"
  - "Чтобы повторить блок try после ошибки"
answer: 0
explain: |
  `finally` выполняется при любом выходе из `try`, поэтому в нём освобождают ресурсы. Исключения он не ловит: если подходящего `catch` нет, после `finally` исключение уходит дальше.
```

```quiz
id: test-finally-return
type: output
part: "finally и порядок выполнения"
prompt: Что выведет код?
code: |
  Console.Write(Check(5));

  static string Check(int n)
  {
      try
      {
          if (n > 0)
              return "плюс ";
          return "ноль ";
      }
      finally
      {
          Console.Write("проверено ");
      }
  }
answer: "проверено плюс"
explain: |
  `return` приготовил значение, но перед возвратом выполняется `finally`. Поэтому сначала печатается «проверено», потом снаружи — результат.
```

```quiz
id: test-guard
type: choice
part: "Бросаем свои: throw, повторный throw и свои классы"
prompt: Метод Register(string email) получил email = null. Какое исключение уместно бросить?
options:
  - "ArgumentNullException"
  - "NullReferenceException"
  - "InvalidOperationException"
  - "FormatException"
answer: 0
explain: |
  Неверен аргумент, и неверен тем, что равен `null` — для этого `ArgumentNullException`, проще всего через `ArgumentNullException.ThrowIfNull(email)`. `NullReferenceException` бросает среда, а не ваш код.
variants:
  - prompt: Метод Pop() вызвали у пустого стека. Какое исключение уместно бросить?
    options:
      - "InvalidOperationException"
      - "ArgumentException"
      - "IndexOutOfRangeException"
      - "NullReferenceException"
    answer: 0
    explain: |
      Аргументов нет, операция недопустима в текущем состоянии объекта — это `InvalidOperationException`. Так и поступает стандартный `Stack<T>.Pop()`.
```

```quiz
id: test-nameof
type: choice
part: "Бросаем свои: throw, повторный throw и свои классы"
prompt: Зачем в throw new ArgumentNullException(nameof(order)) писать nameof(order), а не строку "order"?
options:
  - "При переименовании параметра nameof изменится вместе с ним, а строка останется старой"
  - "Строку нельзя передать в конструктор исключения"
  - "nameof работает быстрее строки во время выполнения"
  - "Без nameof исключение не попадёт в StackTrace"
answer: 0
explain: |
  `nameof` вычисляется компилятором и проверяется им: переименуете параметр — переименуется и имя в исключении. Строку никто не проверит.
```

```quiz
id: test-wrap
type: choice
part: "Бросаем свои: throw, повторный throw и свои классы"
prompt: В catch (IOException ex) бросают своё исключение new SettingsException("Не удалось прочитать настройки", ex). Зачем передавать ex?
options:
  - "Исходная ошибка попадёт в InnerException, и причина не потеряется"
  - "Без ex новое исключение не будет брошено"
  - "Так исходное исключение будет брошено ещё раз после нового"
  - "Чтобы новое исключение получило тип IOException"
answer: 0
explain: |
  Обёртка сообщает об ошибке на уровне вашей задачи, а `InnerException` хранит исходную причину с её стеком — её увидят в логе.
```

```quiz
id: test-when
type: output
part: "Когда ловить: фильтры when и правила"
prompt: Что выведет код?
code: |
  foreach (var age in new[] { -1, 200 })
  {
      try
      {
          throw new ArgumentOutOfRangeException(age < 0 ? "min" : "max");
      }
      catch (ArgumentOutOfRangeException e) when (e.ParamName == "min")
      {
          Console.Write("мало ");
      }
      catch (ArgumentException)
      {
          Console.Write("другое ");
      }
  }
answer: "мало другое"
explain: |
  Для -1 имя параметра `min`, фильтр истинен. Для 200 имя `max`, первый `catch` пропускается, и исключение ловит второй — `ArgumentOutOfRangeException` наследует `ArgumentException`.
```

```quiz
id: test-when-vs-if
type: choice
part: "Когда ловить: фильтры when и правила"
prompt: Чем catch (X e) when (условие) отличается от catch (X e) { if (!условие) throw; ... }?
options:
  - "При ложном фильтре исключение не перехватывается, стек не раскручивается, и проверяются следующие catch"
  - "Ничем, компилятор превращает фильтр в такой же if"
  - "Фильтр when нельзя комбинировать с другими блоками catch"
  - "Фильтр срабатывает уже после блока finally"
answer: 0
explain: |
  Фильтр проверяется до перехвата. Если он ложен, исключение идёт дальше, как будто этот `catch` не подошёл по типу. Вариант с `throw;` сначала ловит исключение, а потом бросает заново, и следующие `catch` того же `try` уже не проверяются.
```

```quiz
id: test-try-pattern
type: choice
part: "Когда ловить: фильтры when и правила"
prompt: Нужно взять цену товара из словаря, а товара может не оказаться. Как правильно?
options:
  - "if (prices.TryGetValue(id, out var price)) ... else ..."
  - "try { var price = prices[id]; } catch (KeyNotFoundException) { ... }"
  - "try { var price = prices[id]; } catch (Exception) { }"
  - "var price = prices[id]; — исключение обработают где-нибудь выше"
answer: 0
explain: |
  Отсутствие ключа здесь ожидаемо, поэтому проверяют его без исключений — `TryGetValue`. Исключение дороже и хуже читается, а пустой `catch (Exception)` ещё и спрячет любые другие ошибки.
```

```quiz
id: test-catch-level
type: choice
part: "Когда ловить: фильтры when и правила"
level: middle
prompt: Где в веб-приложении уместно ловить все исключения через catch (Exception)?
options:
  - "На верхнем уровне обработки запроса: записать в лог и вернуть ответ с ошибкой"
  - "В каждом методе репозитория, чтобы приложение никогда не падало"
  - "Вокруг каждого вызова базы данных с пустым телом catch"
  - "Нигде: catch (Exception) не компилируется"
answer: 0
explain: |
  Общий перехват нужен в одном месте — там, где запрос заканчивается: ошибку пишут в лог и отвечают клиенту. Ловить всё в каждом методе значит прятать ошибки и продолжать работу с неверными данными.
```

```quiz
id: test-filter-unwind
type: choice
part: "Когда ловить: фильтры when и правила"
level: middle
prompt: Что даёт фильтр catch (Exception ex) when (Log(ex)), если Log пишет ошибку в журнал и возвращает false?
options:
  - "Исключение записано в лог, но не перехвачено и идёт дальше с нетронутым стеком"
  - "Исключение перехвачено и подавлено"
  - "Код не скомпилируется: фильтр должен быть выражением сравнения"
  - "Исключение будет записано в лог дважды"
answer: 0
explain: |
  Фильтр выполняется до перехвата. Он вызывает `Log`, а `false` означает «этот catch не подходит», поэтому исключение продолжает подниматься по стеку без раскрутки в этом месте.
```

::::
