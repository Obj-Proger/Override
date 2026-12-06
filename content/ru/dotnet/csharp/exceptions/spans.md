---
id: csharp.exceptions.spans
title: Span<T> и Memory<T>
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 4
requires: [csharp.exceptions.gc]
quickCheck: [span-shares, span-vs-range, ref-struct-field, memory-async]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-span
type: output
prompt: Что выведет код?
code: |
  int[] numbers = [1, 2, 3, 4, 5];
  Span<int> part = numbers.AsSpan(1, 3);
  part[0] = 20;
  Console.Write(string.Join(",", numbers));
answer: "1,20,3,4,5"
explain: |
  `Span<int>` не копирует элементы: это окно в тот же массив, начиная с индекса 1. Запись `part[0]` меняет `numbers[1]`.
variants:
  - code: |
      int[] numbers = [1, 2, 3, 4, 5];
      int[] part = numbers[1..4];
      part[0] = 20;
      Console.Write(string.Join(",", numbers));
    answer: "1,2,3,4,5"
    explain: |
      Диапазон `numbers[1..4]` у массива создаёт новый массив-копию. Изменение копии исходный массив не трогает.
```

::::

::::part Span<T>: окно в память без копирования

Частая задача — работать с **частью** массива или строки: разобрать дату `"2026-12-06"` на числа, взять заголовок из буфера, обработать половину массива. Обычные способы создают копии:

```csharp
string date = "2026-12-06";
int year = int.Parse(date.Substring(0, 4));   // Substring создаёт новую строку
int[] tail = numbers[2..];                     // диапазон массива создаёт новый массив
```

Каждая копия — выделение памяти и лишняя работа для сборщика мусора. В горячем коде — разборе запросов, логов, файлов — это заметно.

**`Span<T>`** — это структура, которая описывает **непрерывный участок памяти**: где он начинается и сколько в нём элементов. Сами элементы она не хранит и не копирует, а смотрит на чужие — массива, строки, памяти на стеке.

```csharp
int[] numbers = [10, 20, 30, 40, 50];
Span<int> all = numbers;                 // весь массив, без копирования
Span<int> middle = numbers.AsSpan(1, 3); // элементы с индекса 1, три штуки: 20, 30, 40
Span<int> tail = all[3..];               // срез среза: 40, 50 — тоже без копирования

middle[0] = 99;                          // меняет numbers[1]
Console.WriteLine(numbers[1]);           // 99
```

![Span — окно в массив](span-window.svg "Span хранит только начало и длину и смотрит на элементы исходного массива; изменения через Span видны в массиве, а диапазон массива создаёт копию")

У `Span<T>` есть почти всё, что у массива: индексатор, `Length`, индекс с конца `^1`, диапазоны `[1..3]`, `foreach`, а также `Slice`, `Fill`, `Clear`, `CopyTo`, `IndexOf`, `SequenceEqual`. **Диапазон у `Span` возвращает новый `Span`** на тот же участок памяти, а у массива — новый массив-копию.

**`ReadOnlySpan<T>`** — то же окно, но только для чтения. Строки в .NET неизменяемы, поэтому строка даёт именно `ReadOnlySpan<char>`:

```csharp
ReadOnlySpan<char> date = "2026-12-06";
int year = int.Parse(date[..4]);      // "2026" — без новой строки
int month = int.Parse(date[5..7]);    // "12"
int day = int.Parse(date[8..]);       // "06"
```

Многие методы стандартной библиотеки принимают `ReadOnlySpan<char>`: `int.Parse`, `double.TryParse`, `Guid.Parse`, сравнение `SequenceEqual`, `StartsWith`, `Trim`. Поэтому разбор текста можно делать вообще без промежуточных строк.

```quiz
id: span-shares
type: output
prompt: Что выведет код?
code: |
  int[] data = [1, 2, 3, 4, 5, 6];
  Span<int> span = data;
  span.Slice(3).Fill(0);
  span[0] = 9;
  Console.Write(string.Join(",", data));
answer: "9,2,3,0,0,0"
explain: |
  `Span` и его срезы смотрят на элементы массива. `Slice(3)` — участок с индекса 3 до конца, `Fill(0)` обнуляет его в самом массиве; `span[0]` меняет первый элемент.
variants:
  - code: |
      int[] data = [1, 2, 3, 4, 5, 6];
      Span<int> span = data.AsSpan(2, 3);
      span[^1] = 0;
      span[0] = 9;
      Console.Write(string.Join(",", data));
    answer: "1,2,9,4,0,6"
    explain: |
      Окно начинается с индекса 2 массива и содержит 3 элемента: `data[2]`, `data[3]`, `data[4]`. `span[0]` — это `data[2]`, `span[^1]` — `data[4]`.
```

```quiz
id: span-vs-range
type: choice
prompt: Чем отличаются data[1..3] и data.AsSpan()[1..3], если data — массив int[]?
options:
  - "Первое создаёт новый массив-копию, второе — Span на те же элементы без копирования"
  - "Ничем, оба создают копию"
  - "Ничем, оба смотрят на исходный массив"
  - "Первое смотрит на исходный массив, второе создаёт копию"
answer: 0
explain: |
  Диапазон у массива возвращает новый массив. Диапазон у `Span` возвращает новый `Span` на тот же участок памяти — изменения через него видны в `data`.
variants:
  - prompt: Чем отличаются text.Substring(0, 4) и text.AsSpan(0, 4), если text — строка?
    options:
      - "Substring создаёт новую строку, AsSpan — окно ReadOnlySpan<char> в исходную строку без копирования"
      - "Ничем, оба создают новую строку"
      - "AsSpan создаёт изменяемую копию строки"
      - "Substring работает быстрее, потому что не создаёт объектов"
    answer: 0
    explain: |
      `Substring` выделяет память под новую строку и копирует символы. `AsSpan` только указывает на участок существующей строки, и менять через него нельзя: строки неизменяемы.
```

```quiz
id: span-parse
type: output
prompt: Что выведет код?
code: |
  ReadOnlySpan<char> time = "09:45:30";
  int hours = int.Parse(time[..2]);
  int minutes = int.Parse(time[3..5]);
  Console.Write(hours * 60 + minutes);
answer: "585"
explain: |
  `time[..2]` — символы `"09"`, `time[3..5]` — `"45"`. `int.Parse` принимает `ReadOnlySpan<char>`, так что строки-копии не создаются. 9 · 60 + 45 = 585.
variants:
  - code: |
      ReadOnlySpan<char> code = "RU-2026-77";
      int dash = code.LastIndexOf('-');
      int region = int.Parse(code[(dash + 1)..]);
      Console.Write(region + 1);
    answer: "78"
    explain: |
      `LastIndexOf` находит последний дефис — индекс 7. Срез после него — `"77"`, `int.Parse` разбирает его без создания новой строки.
```

::::

::::part Ограничения: Span живёт только на стеке

`Span<T>` объявлен как **`ref struct`** — структура, которая может существовать **только на стеке**. Причина в том, что `Span` может указывать на память, которая сама живёт на стеке и исчезает при выходе из метода:

```csharp
Span<byte> buffer = stackalloc byte[256];   // 256 байт прямо на стеке, без кучи
```

Если бы такой `Span` можно было сохранить в поле объекта, после выхода из метода он указывал бы на освобождённую память. Компилятор не даёт этого сделать. Поэтому `Span<T>` и `ReadOnlySpan<T>` **нельзя**:

- сделать полем класса или обычной структуры (только полем другой `ref struct`);
- упаковать — привести к `object` или к интерфейсу;
- положить в `List<T>`, массив или использовать как аргумент типа обобщения;
- захватить в лямбду;
- держать в переменной через `await` в `async`-методе и через `yield return` в итераторе.

```csharp
public class Parser
{
    private Span<char> _buffer;        // ошибка компиляции: Span нельзя хранить в поле класса
}

var spans = new List<Span<int>>();     // ошибка компиляции
```

Зато `Span` можно принимать в параметрах, возвращать из методов (если он указывает не на локальный `stackalloc`) и передавать дальше — это его основное применение: **методы, которые работают с участком данных, не зная, откуда он**.

```csharp
static int Sum(ReadOnlySpan<int> values)
{
    int sum = 0;
    foreach (var v in values)
        sum += v;
    return sum;
}

int[] array = [1, 2, 3, 4];
Sum(array);              // весь массив
Sum(array.AsSpan(2));    // только хвост, без копии
Sum([5, 6]);             // выражение коллекции
```

Метод с параметром `ReadOnlySpan<T>` принимает и массив, и часть массива, и память на стеке. Если метод только читает данные, `ReadOnlySpan<T>` удобнее `T[]`.

```quiz
id: ref-struct-field
type: find-bug
prompt: В какой строке ошибка компиляции?
code: |
  public class LineReader
  {
      private readonly string _text;
      private ReadOnlySpan<char> _rest;

      public LineReader(string text) => _text = text;

      public int Length => _text.Length;
  }
answer: 4
explain: |
  `ReadOnlySpan<char>` — `ref struct`, она может жить только на стеке, а поле класса находится в куче. Нужно хранить строку и позицию (или `ReadOnlyMemory<char>`), а `Span` получать в методе.
variants:
  - code: |
      int[] numbers = [1, 2, 3, 4];
      Span<int> first = numbers.AsSpan(0, 2);
      Span<int> second = numbers.AsSpan(2);
      var parts = new List<Span<int>> { first, second };
      Console.WriteLine(parts.Count);
    answer: 4
    explain: |
      `Span<int>` нельзя использовать как аргумент типа: элементы `List<T>` хранятся в массиве в куче, а `Span` может жить только на стеке.
```

```quiz
id: span-param
type: choice
prompt: Метод считает сумму чисел и не меняет их. Какой тип параметра удобнее всего, если его вызывают и с целыми массивами, и с их частями?
options:
  - "ReadOnlySpan<int>"
  - "int[]"
  - "List<int>"
  - "object"
answer: 0
explain: |
  В `ReadOnlySpan<int>` неявно превращается массив, а часть массива передаётся через `AsSpan(start, length)` без копирования. С параметром `int[]` для части пришлось бы создавать новый массив.
```

```quiz
id: span-why-stack
type: choice
prompt: Почему Span<T> нельзя хранить в поле класса?
options:
  - "Span может указывать на память стека, которая исчезнет после выхода из метода, а объект класса живёт дольше"
  - "Span слишком большой для поля"
  - "Span нельзя копировать"
  - "Поля класса не могут быть структурами"
answer: 0
explain: |
  `Span` бывает окном в `stackalloc`-буфер или локальные данные. Поэтому он объявлен `ref struct`, и компилятор запрещает всё, что позволило бы ему пережить метод: поля классов, упаковку, лямбды, `await`.
```

::::

::::part Memory<T> и когда это всё нужно

Если участок данных нужно **сохранить** — в поле, в коллекции, через `await`, — используют **`Memory<T>`** и **`ReadOnlyMemory<T>`**. Это обычная структура (не `ref struct`), она тоже описывает участок массива или строки без копирования, но не может указывать на стек — поэтому её можно хранить где угодно.

```csharp
public class Message
{
    public ReadOnlyMemory<byte> Body { get; }     // можно хранить в поле

    public Message(byte[] buffer, int start, int length) =>
        Body = buffer.AsMemory(start, length);
}

async Task SendAsync(ReadOnlyMemory<byte> data)
{
    await stream.WriteAsync(data);              // через await — можно
}
```

Когда нужно работать с элементами, из `Memory` берут `Span` через свойство `.Span` — в синхронном участке кода:

```csharp
int Count(ReadOnlyMemory<char> text, char c)
{
    ReadOnlySpan<char> span = text.Span;
    int n = 0;
    foreach (var ch in span)
        if (ch == c) n++;
    return n;
}
```

Правило выбора:

- синхронный метод получает участок данных и сразу с ним работает — **`Span<T>` / `ReadOnlySpan<T>`**;
- участок нужно сохранить или передать через `await` — **`Memory<T>` / `ReadOnlyMemory<T>`**.

**Когда это нужно на практике.** В обычном коде приложений — контроллерах, сервисах, работе с базой — `Span` встречается редко, и строки с массивами там в порядке. `Span` и `Memory` нужны, когда код обрабатывает **много данных и важна каждая аллокация**: разбор протоколов и файлов, сериализация, работа с сетью, библиотеки. Большая часть стандартной библиотеки .NET (`System.Text.Json`, Kestrel, `int.Parse`) построена на них — поэтому новые версии .NET быстрее. На собеседовании ждут, что вы понимаете, **что** это (окно в память без копирования), **почему** `Span` живёт только на стеке и чем от него отличается `Memory`.

```quiz
id: memory-async
type: choice
prompt: Асинхронный метод получает часть буфера и передаёт её в await stream.WriteAsync(...). Какой тип параметра выбрать?
options:
  - "ReadOnlyMemory<byte>"
  - "ReadOnlySpan<byte>"
  - "Span<byte>"
  - "stackalloc byte[]"
answer: 0
explain: |
  `Span` нельзя держать через `await`: метод может продолжиться в другом месте, а `Span` живёт только на стеке. `ReadOnlyMemory<byte>` — обычная структура, её можно передавать в асинхронный код.
variants:
  - prompt: Класс должен хранить в поле участок массива байт без копирования. Какой тип поля выбрать?
    options:
      - "ReadOnlyMemory<byte>"
      - "ReadOnlySpan<byte>"
      - "Span<byte>"
      - "byte*"
    answer: 0
    explain: |
      `Span` — `ref struct`, полем класса быть не может. `Memory<T>` описывает тот же участок без копирования, но хранится где угодно. Работать с элементами можно через его свойство `.Span`.
```

```quiz
id: span-when
type: choice
prompt: Где Span<T> даёт заметную пользу?
options:
  - "При разборе большого количества текста или двоичных данных, где лишние копии создают нагрузку на сборщик мусора"
  - "В любом методе вместо всех массивов и строк"
  - "При хранении данных в базе"
  - "Для объектов, которые должны жить всю программу"
answer: 0
explain: |
  `Span` убирает промежуточные копии. Это важно, когда данных много: разбор файлов, протоколов, сериализация. В обычной бизнес-логике выигрыш незаметен, а код усложняется.
```

:::level middle

**`stackalloc` и `ArrayPool`.** Небольшой временный буфер можно выделить на стеке — `Span<byte> buf = stackalloc byte[128];` — память освободится при выходе из метода без участия сборщика. Стек маленький (обычно 1 МБ), поэтому так делают только для небольших буферов известного размера. Для больших — пул:

```csharp
byte[] rented = ArrayPool<byte>.Shared.Rent(size);   // может вернуть массив больше size
try
{
    Span<byte> buffer = rented.AsSpan(0, size);
    Fill(buffer);
}
finally
{
    ArrayPool<byte>.Shared.Return(rented);
}
```

Частый приём — сочетать оба способа: `stackalloc` для маленьких размеров и пул для больших.

**`string.Create`** создаёт строку и даёт заполнить её символы через `Span<char>` прямо при создании — без промежуточного буфера и без `StringBuilder`.

```quiz
id: array-pool
type: choice
level: middle
prompt: Зачем при работе с ArrayPool<byte>.Shared.Rent(size) брать span через AsSpan(0, size)?
options:
  - "Пул может вернуть массив длиннее, чем запрошено, а нужны только первые size элементов"
  - "Иначе массив не вернётся в пул"
  - "Rent возвращает массив только для чтения"
  - "AsSpan очищает массив от старых данных"
answer: 0
explain: |
  `Rent` гарантирует длину не меньше запрошенной, но может отдать массив побольше — и с данными от прошлого использования. Работают с участком нужной длины, а массив обязательно возвращают через `Return`.
```

:::

::::

::::practice

```quiz
id: count-words-task
type: code
lang: csharp
prompt: |
  Допишите метод `CountFields`: он считает, сколько полей в строке, разделённой символом `separator`. Пустые поля тоже считаются: в `"a,,b"` три поля, в пустой строке — одно. Используйте `ReadOnlySpan<char>` и не создавайте подстрок (`Split` и `Substring` не нужны).
starter: |
  public static class Csv
  {
      public static int CountFields(ReadOnlySpan<char> line, char separator)
      {
      }
  }
tests: |
  Assert.Equal(3, Csv.CountFields("a,b,c", ','));
  Assert.Equal(3, Csv.CountFields("a,,b", ','));
  Assert.Equal(1, Csv.CountFields("", ','));
  Assert.Equal(2, Csv.CountFields(";", ';'));
  Assert.Equal(1, Csv.CountFields("abc", ','));
  string row = "id;name;price;count";
  Assert.Equal(2, Csv.CountFields(row.AsSpan(8), ';'));
solution: |
  public static class Csv
  {
      public static int CountFields(ReadOnlySpan<char> line, char separator)
      {
          int count = 1;
          foreach (var c in line)
          {
              if (c == separator)
                  count++;
          }

          return count;
      }
  }
explain: |
  Полей на одно больше, чем разделителей. `foreach` по `ReadOnlySpan<char>` идёт по символам без копирования, а вызвать метод можно и со строкой, и с её частью через `AsSpan`.
variants:
  - prompt: |
      Допишите метод `SumDigits`: он возвращает сумму цифр `'0'`–`'9'` в тексте, остальные символы пропускает. Используйте `ReadOnlySpan<char>` и не создавайте подстрок.
    starter: |
      public static class Digits
      {
          public static int SumDigits(ReadOnlySpan<char> text)
          {
          }
      }
    tests: |
      Assert.Equal(6, Digits.SumDigits("1a2b3"));
      Assert.Equal(0, Digits.SumDigits(""));
      Assert.Equal(0, Digits.SumDigits("abc"));
      Assert.Equal(16, Digits.SumDigits("+7 (900)"));
      string code = "AB-1234-99";
      Assert.Equal(10, Digits.SumDigits(code.AsSpan(3, 4)));
    solution: |
      public static class Digits
      {
          public static int SumDigits(ReadOnlySpan<char> text)
          {
              int sum = 0;
              foreach (var c in text)
              {
                  if (c >= '0' && c <= '9')
                      sum += c - '0';
              }

              return sum;
          }
      }
    explain: |
      `c - '0'` превращает символ цифры в её значение: коды цифр идут подряд. Метод работает и со строкой, и с её частью через `AsSpan`, ничего не копируя.
```

```quiz
id: parse-date-task
type: code
lang: csharp
prompt: |
  Допишите метод `Parse`: строка в формате `ДД.ММ.ГГГГ` превращается в `DateOnly`. Возьмите части через срезы `ReadOnlySpan<char>` и `int.Parse` — без `Split` и `Substring`.
starter: |
  public static class RuDate
  {
      public static DateOnly Parse(ReadOnlySpan<char> text)
      {
      }
  }
tests: |
  Assert.Equal(new DateOnly(2026, 12, 6), RuDate.Parse("06.12.2026"));
  Assert.Equal(new DateOnly(1999, 1, 31), RuDate.Parse("31.01.1999"));
  string log = "[05.03.2025] старт";
  Assert.Equal(new DateOnly(2025, 3, 5), RuDate.Parse(log.AsSpan(1, 10)));
solution: |
  public static class RuDate
  {
      public static DateOnly Parse(ReadOnlySpan<char> text)
      {
          int day = int.Parse(text[..2]);
          int month = int.Parse(text[3..5]);
          int year = int.Parse(text[6..10]);
          return new DateOnly(year, month, day);
      }
  }
explain: |
  Срезы `ReadOnlySpan<char>` указывают на символы исходной строки, а `int.Parse` принимает их напрямую. Ни одной промежуточной строки не создаётся.
variants:
  - prompt: |
      Допишите метод `ToSeconds`: строка в формате `ЧЧ:ММ:СС` превращается в число секунд с начала суток. Возьмите части через срезы `ReadOnlySpan<char>` и `int.Parse` — без `Split` и `Substring`.
    starter: |
      public static class Clock
      {
          public static int ToSeconds(ReadOnlySpan<char> text)
          {
          }
      }
    tests: |
      Assert.Equal(0, Clock.ToSeconds("00:00:00"));
      Assert.Equal(3661, Clock.ToSeconds("01:01:01"));
      Assert.Equal(86399, Clock.ToSeconds("23:59:59"));
      string line = "start=09:30:00";
      Assert.Equal(34200, Clock.ToSeconds(line.AsSpan(6)));
    solution: |
      public static class Clock
      {
          public static int ToSeconds(ReadOnlySpan<char> text)
          {
              int hours = int.Parse(text[..2]);
              int minutes = int.Parse(text[3..5]);
              int seconds = int.Parse(text[6..8]);
              return hours * 3600 + minutes * 60 + seconds;
          }
      }
    explain: |
      Срезы указывают на символы исходной строки, `int.Parse` принимает их напрямую — промежуточных строк нет.
```

::::

::::traps

- **`Span` не копирует.** Изменения через него видны в исходном массиве.
- **Диапазон у массива — копия, у `Span` — нет.** `array[1..3]` и `array.AsSpan()[1..3]` ведут себя по-разному.
- **Строка даёт только `ReadOnlySpan<char>`** — строки неизменяемы.
- **`Span` — `ref struct`:** не в поле класса, не в коллекции, не в лямбде, не через `await`.
- **Хранить или передавать в асинхронный код — `Memory<T>`**, работать с элементами — через `.Span`.
- **`ArrayPool.Rent` может вернуть массив длиннее** — берите участок нужной длины и возвращайте массив через `Return`.

::::

::::summary

```quiz
id: spans-recall
type: recall
prompt: Что такое Span<T>, почему он ref struct, чем от него отличается Memory<T> и где они нужны?
answer: |
  **Span<T>** — структура «начало + длина», окно в непрерывную память: массив, строку (`ReadOnlySpan<char>`), `stackalloc`. Не копирует элементы; изменения видны в исходных данных. Есть индексатор, `Length`, срезы (`[1..3]`, `Slice`) — тоже без копирования, в отличие от диапазона массива и `Substring`. Многие методы (`int.Parse`, `TryParse`) принимают `ReadOnlySpan<char>`.
  **ref struct:** `Span` может указывать на стек, поэтому сам живёт только на стеке: нельзя в поле класса, в коллекцию, в обобщение, упаковать, захватить в лямбду, держать через `await` и `yield`. Можно в параметрах и локальных переменных.
  **Memory<T> / ReadOnlyMemory<T>:** тот же участок массива или строки без копирования, но обычная структура — можно хранить в полях и передавать в `async`; элементы — через `.Span`.
  **Где нужны:** горячий код с большим объёмом данных — разбор текста и протоколов, сериализация, сеть; цель — меньше аллокаций и нагрузки на GC. Большие временные буферы — `ArrayPool<T>.Shared` (`Rent`/`Return`), маленькие — `stackalloc`.
```

::::

::::test

```quiz
id: test-span-what
type: choice
part: "Span<T>: окно в память без копирования"
prompt: Что хранит Span<int>, созданный через array.AsSpan(2, 5)?
options:
  - "Ссылку на начало участка в массиве и длину 5"
  - "Копию пяти элементов массива"
  - "Копию всего массива и индексы 2 и 5"
  - "Новый массив из пяти элементов в куче"
answer: 0
explain: |
  `Span` описывает участок чужой памяти: где он начинается и сколько в нём элементов. Сами элементы остаются в массиве.
```

```quiz
id: test-span-output
type: output
part: "Span<T>: окно в память без копирования"
prompt: Что выведет код?
code: |
  int[] a = [5, 6, 7, 8];
  Span<int> s = a.AsSpan(1);
  s[0] += 10;
  s = s[1..];
  s[0] += 100;
  Console.Write(string.Join(",", a));
answer: "5,16,107,8"
explain: |
  `a.AsSpan(1)` начинается с `a[1]`, поэтому `s[0] += 10` меняет 6 на 16. Срез `s[1..]` начинается с `a[2]`, и `s[0] += 100` меняет 7 на 107.
variants:
  - code: |
      int[] a = [5, 6, 7, 8];
      int[] copy = a[1..];
      Span<int> s = a.AsSpan(1);
      copy[0] = 0;
      s[^1] = 0;
      Console.Write(string.Join(",", a));
    answer: "5,6,7,0"
    explain: |
      `a[1..]` — копия, её изменение массив не трогает. `s[^1]` — последний элемент окна, то есть `a[3]`.
```

```quiz
id: test-string-span
type: choice
part: "Span<T>: окно в память без копирования"
prompt: Какой тип получится из строки через "текст".AsSpan()?
options:
  - "ReadOnlySpan<char>"
  - "Span<char>"
  - "Memory<char>"
  - "char[]"
answer: 0
explain: |
  Строки в .NET неизменяемы, поэтому окно в строку бывает только для чтения.
```

```quiz
id: test-span-parse
type: output
part: "Span<T>: окно в память без копирования"
prompt: Что выведет код?
code: |
  ReadOnlySpan<char> line = "price=1250;qty=3";
  int eq = line.IndexOf('=');
  int semi = line.IndexOf(';');
  int price = int.Parse(line[(eq + 1)..semi]);
  Console.Write(price * 2);
answer: "2500"
explain: |
  Между первым `=` (индекс 5) и `;` (индекс 10) — символы `"1250"`. `int.Parse` разбирает срез без создания строки.
```

```quiz
id: test-ref-struct
type: multi
part: "Ограничения: Span живёт только на стеке"
prompt: Что из перечисленного нельзя сделать со Span<int>?
options:
  - "Объявить поле типа Span<int> в обычном классе"
  - "Добавить Span<int> в List<Span<int>>"
  - "Принять Span<int> параметром метода"
  - "Объявить локальную переменную типа Span<int> в обычном (не async) методе"
answer: [0, 1]
explain: |
  `Span` — `ref struct` и живёт только на стеке. Поле класса и элемент списка находятся в куче — это запрещено. Параметры и локальные переменные синхронного метода — на стеке, это и есть основное применение.
```

```quiz
id: test-stackalloc
type: choice
part: "Ограничения: Span живёт только на стеке"
prompt: Что делает строка Span<byte> buffer = stackalloc byte[64];?
options:
  - "Выделяет 64 байта на стеке; память освободится при выходе из метода без сборщика мусора"
  - "Создаёт массив byte[64] в куче"
  - "Создаёт массив в куче больших объектов"
  - "Резервирует 64 байта, которые нужно освободить вручную"
answer: 0
explain: |
  `stackalloc` берёт память на стеке текущего метода. Ничего не нужно освобождать, и сборщик в этом не участвует. Именно поэтому `Span` не может пережить метод.
```

```quiz
id: test-lambda-span
type: find-bug
part: "Ограничения: Span живёт только на стеке"
prompt: В какой строке ошибка компиляции?
code: |
  int[] numbers = [3, 1, 2];
  Span<int> span = numbers;
  span.Sort();
  Func<int> first = () => span[0];
  Console.WriteLine(first());
answer: 4
explain: |
  Лямбда, захватывающая переменную, переносит её в объект в куче. `Span` — `ref struct` и не может жить в куче, поэтому захватывать его в лямбду нельзя.
```

```quiz
id: test-readonly-param
type: choice
part: "Ограничения: Span живёт только на стеке"
prompt: Метод static double Average(ReadOnlySpan<double> values). Что можно передать ему без создания копии?
options:
  - "И весь массив double[], и его часть через AsSpan(start, length)"
  - "Только весь массив целиком"
  - "Только List<double>"
  - "Только результат stackalloc"
answer: 0
explain: |
  Массив неявно превращается в `ReadOnlySpan<double>`, а часть передаётся через `AsSpan`. Метод не знает и не должен знать, откуда пришли данные.
```

```quiz
id: test-memory-vs-span
type: choice
part: "Memory<T> и когда это всё нужно"
prompt: Чем Memory<T> отличается от Span<T>?
options:
  - "Memory<T> — обычная структура: её можно хранить в полях и передавать через await, а элементы получать через .Span"
  - "Memory<T> всегда копирует данные"
  - "Memory<T> работает только со строками"
  - "Memory<T> может указывать на stackalloc, а Span<T> нет"
answer: 0
explain: |
  Оба описывают участок без копирования. `Span` — `ref struct` и может указывать на стек, поэтому ограничен стеком. `Memory` на стек не указывает, поэтому хранится где угодно.
```

```quiz
id: test-memory-span-prop
type: choice
part: "Memory<T> и когда это всё нужно"
prompt: Как перебрать элементы ReadOnlyMemory<char> в синхронном коде?
options:
  - "Взять его свойство .Span и перебрать ReadOnlySpan<char>"
  - "Вызвать ToString() и перебрать строку — это бесплатно"
  - "Перебрать напрямую через индексатор memory[i]"
  - "Сначала скопировать в массив через ToArray()"
answer: 0
explain: |
  Индексатора у `Memory` нет. Работать с элементами нужно через `Span`, полученный из свойства `.Span`. `ToString` и `ToArray` создают копии.
```

```quiz
id: test-when-span
type: choice
part: "Memory<T> и когда это всё нужно"
prompt: Стоит ли переписать все строки и массивы в обычном сервисе заказов на Span<T>?
options:
  - "Нет: выигрыш заметен только там, где обрабатывается много данных и важны аллокации"
  - "Да, Span всегда быстрее и проще"
  - "Да, иначе сборщик мусора не справится"
  - "Нет, потому что Span нельзя использовать в веб-приложениях"
answer: 0
explain: |
  `Span` убирает копии в горячем коде: разборе, сериализации, сетевых протоколах. В обычной бизнес-логике разница незаметна, а ограничения `ref struct` усложняют код.
```

```quiz
id: test-pool-return
type: choice
part: "Memory<T> и когда это всё нужно"
level: middle
prompt: Что важно сделать с массивом из ArrayPool<byte>.Shared.Rent(...) после работы?
options:
  - "Вернуть его через Return, обычно в finally"
  - "Вызвать у него Dispose"
  - "Ничего: сборщик мусора вернёт его в пул"
  - "Обнулить ссылку, чтобы пул его забрал"
answer: 0
explain: |
  Пул не знает, когда массив освободился. Если не вызвать `Return`, массив просто станет мусором, и пул не даст выигрыша. `finally` гарантирует возврат даже при исключении.
```

```quiz
id: test-stackalloc-size
type: choice
part: "Memory<T> и когда это всё нужно"
level: middle
prompt: Почему stackalloc не используют для буферов размером в мегабайты?
options:
  - "Стек маленький, обычно около 1 МБ, и большой буфер переполнит его"
  - "stackalloc не умеет выделять больше 256 байт"
  - "Такой буфер попадёт в LOH"
  - "Память stackalloc нужно освобождать вручную"
answer: 0
explain: |
  Переполнение стека завершает процесс, и перехватить его нельзя. Поэтому на стеке выделяют только маленькие буферы известного размера, а большие берут из `ArrayPool`.
```

::::
