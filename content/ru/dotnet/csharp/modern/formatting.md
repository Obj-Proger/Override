---
id: csharp.modern.formatting
title: Форматирование, культура и разбор строк
level: junior
tracks: [backend, fullstack]
minutes: 30
order: 3
requires: [csharp.basics.strings, csharp.modern.nullable]
quickCheck: [format-f2, parse-culture, tryparse-result, ordinal-compare]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-format
type: output
prompt: Что выведет код?
code: |
  double price = 7.5;
  int count = 3;
  Console.WriteLine($"{count} шт. по {price:F2}".Replace(',', '.'));
answer: "3 шт. по 7.50"
explain: |
  Формат `F2` всегда пишет две цифры после запятой: 7.5 превращается в 7.50. `Replace` здесь только для того, чтобы ответ не зависел от разделителя в системе.
variants:
  - code: |
      int n = 7;
      Console.WriteLine($"[{n:D3}]");
    answer: "[007]"
    explain: |
      `D3` дополняет целое число нулями слева до трёх цифр.
```

::::

::::part Строки формата

### Зачем форматировать

Число `1234.5` в программе — просто значение. Человеку же нужно увидеть «1 234,50 ₽» в чеке, «25 %» в отчёте или «007» в номере. **Строка формата** говорит, как превратить значение в текст.

Формат пишут после двоеточия в интерполяции или передают в `ToString`:

```csharp
double x = 3.14159;
string a = $"{x:F2}";         // "3.14"
string b = x.ToString("F2");  // то же самое
```

### Стандартные форматы чисел

Стандартный формат — это буква и, по желанию, число (точность).

| Формат | Что делает | Пример | Результат (без учёта культуры) |
|---|---|---|---|
| `F2` | фиксированное число знаков после запятой | `3.14159` | `3.14` |
| `N2` | как `F`, плюс разделитель тысяч | `1234567.8` | `1,234,567.80` |
| `D5` | целое, дополненное нулями слева | `42` | `00042` |
| `P1` | процент: умножает на 100 | `0.256` | `25.6 %` |
| `C` | денежная сумма в валюте культуры | `1500` | зависит от культуры |
| `X` | шестнадцатеричное | `255` | `FF` |

Разберём главное:

- `F` и `N` **округляют**: `2.675` с форматом `F2` может дать `2.67` или `2.68` — `double` хранит число неточно. Для денег берут `decimal`.
- `D` работает только с целыми числами.
- `P` сам умножает на 100. Ошибка новичка — передать уже готовые 25 и получить «2 500 %».

### Свои форматы

Если стандартных мало, формат собирают из символов:

- `0` — цифра обязательно (если её нет, будет 0);
- `#` — цифра, если она есть;
- `.` и `,` — место десятичного разделителя и разделителя тысяч.

```csharp
Console.WriteLine(5.ToString("000"));     // 005
Console.WriteLine(5.5.ToString("0.00"));  // 5.50
Console.WriteLine(5.5.ToString("#.##"));  // 5.5
Console.WriteLine(0.5.ToString("#.##"));  // .5 — ноль перед точкой не обязателен
```

### Выравнивание

После запятой в интерполяции пишут ширину поля. Положительная — выравнивание вправо, отрицательная — влево. Так делают ровные столбцы:

```csharp
Console.WriteLine($"|{"чай",-6}|{42,5}|");  // |чай   |   42|
```

Ширину и формат можно сочетать: `{price,10:F2}`.

```quiz
id: format-f2
type: output
prompt: Что выведет код?
code: |
  using System.Globalization;

  var inv = CultureInfo.InvariantCulture;
  Console.WriteLine(12.3456.ToString("F2", inv) + " " + 12.ToString("F1", inv) + " " + 0.5.ToString("P0", inv));
answer: "12.35 12.0 50 %"
explain: |
  `F2` округляет до двух знаков: 12.35. `F1` для целого 12 добавит один ноль после точки. `P0` умножает на 100 и не пишет дробную часть: 50 %.
variants:
  - code: |
      using System.Globalization;

      var inv = CultureInfo.InvariantCulture;
      Console.WriteLine(7.ToString("D3", inv) + " " + 255.ToString("X", inv) + " " + 3.14159.ToString("0.0", inv));
    answer: "007 FF 3.1"
    explain: |
      `D3` дополняет нулями до трёх цифр. `X` — шестнадцатеричная запись 255. `0.0` — одна цифра после точки, с округлением.
```

```quiz
id: format-align
type: output
prompt: Что выведет код?
code: |
  Console.WriteLine($"[{"ab",4}][{"ab",-4}]");
answer: "[  ab][ab  ]"
explain: |
  Ширина 4 означает поле из четырёх символов. Положительная ширина прижимает текст вправо, отрицательная — влево. Недостающее место заполняется пробелами.
```

::::

::::part Культура: числа и даты

### Одно число — разные записи

В России пишут «1 234,5», в США — «1,234.5», в Германии — «1.234,5». Запятая, точка, пробел — всё зависит от страны. В .NET эти правила хранит класс **`CultureInfo`** (пространство `System.Globalization`). Культура определяет:

- десятичный разделитель и разделитель тысяч;
- символ валюты;
- формат дат, названия месяцев и дней недели;
- правила сравнения и смены регистра букв.

### Текущая культура

Если культуру не указать, `ToString`, `Parse` и интерполяция используют **текущую культуру** — `CultureInfo.CurrentCulture`. Её берут из настроек операционной системы или задают для потока.

```csharp
double x = 1.5;
Console.WriteLine(x.ToString());  // "1,5" на русской Windows, "1.5" на сервере с английской
```

Получается, что **один и тот же код** выводит разное на разных машинах. На ноутбуке разработчика всё работает, а на сервере в другой стране — нет.

### Инвариантная культура

Для текста, который читает **программа** (JSON, CSV, логи, ключи кэша, SQL), берут **`CultureInfo.InvariantCulture`**. Это фиксированная культура «без страны»: точка как разделитель, английские названия. Она одинаковая везде.

```csharp
using System.Globalization;

double x = 1.5;
string forFile = x.ToString(CultureInfo.InvariantCulture);  // всегда "1.5"
string forUser = x.ToString(new CultureInfo("ru-RU"));      // "1,5"
```

Правило:

- **для человека** — его культура (текущая или выбранная в настройках);
- **для программы** — инвариантная.

### Даты

Даты форматируются так же: стандартными буквами и своими шаблонами.

```csharp
var ru = new CultureInfo("ru-RU");
var d = new DateTime(2025, 3, 7);
Console.WriteLine(d.ToString("d", ru));             // 07.03.2025
Console.WriteLine(d.ToString("dd MMMM yyyy", ru));  // 07 марта 2025
Console.WriteLine(d.ToString("yyyy-MM-dd"));        // 2025-03-07
```

Частые символы шаблона: `yyyy` — год, `MM` — месяц числом, `MMMM` — название месяца, `dd` — день, `HH` — часы (0–23), `mm` — минуты, `ss` — секунды. Внимание: `MM` — месяц, а `mm` — минуты. Перепутать их — классическая ошибка.

Для обмена между программами даты пишут в формате **ISO 8601**: `2025-03-07T14:30:00`. Его выдаёт формат `"O"` (или `"s"` без долей секунды).

```quiz
id: invariant-when
type: multi
prompt: В каких случаях число нужно форматировать с CultureInfo.InvariantCulture?
options:
  - "Запись в CSV-файл, который читает другая программа"
  - "Формирование JSON для API"
  - "Ключ для кэша, собранный из чисел"
  - "Сумма в чеке, который видит покупатель"
answer: [0, 1, 2]
explain: |
  Всё, что читает программа, должно выглядеть одинаково на любой машине — это инвариантная культура. Покупателю показывают число в привычной ему записи, то есть в его культуре.
```

```quiz
id: date-format
type: output
prompt: Что выведет код?
code: |
  var d = new DateTime(2024, 12, 5, 9, 7, 3);
  Console.WriteLine(d.ToString("yyyy-MM-dd HH:mm"));
answer: "2024-12-05 09:07"
explain: |
  `MM` — месяц двумя цифрами, `dd` — день, `HH` — часы от 00 до 23, `mm` — минуты. Секунды в шаблоне не указаны и не выводятся.
variants:
  - code: |
      var d = new DateTime(2024, 1, 2, 15, 4, 5);
      Console.WriteLine(d.ToString("dd.MM.yy HH:mm:ss"));
    answer: "02.01.24 15:04:05"
    explain: |
      `yy` — две последние цифры года, `HH` — часы в 24-часовом формате, `ss` — секунды.
```

::::

::::part Разбор строк и сравнение

### Разбор: строка в число

Обратная задача — получить число из текста. Для этого есть `Parse` и `TryParse`, и культура важна и здесь:

```csharp
using System.Globalization;

double a = double.Parse("3.5", CultureInfo.InvariantCulture);  // 3.5
double b = double.Parse("3,5", new CultureInfo("ru-RU"));      // 3.5
```

Классическая ошибка: читать файл с точками через `double.Parse(text)` без культуры. На русской системе `"3.5"` либо не разберётся, либо разберётся неправильно (точка может быть принята за разделитель тысяч, и выйдет 35). Поэтому данные из файлов и API **всегда** разбирают с явной культурой.

### Parse или TryParse

- `Parse` бросает `FormatException`, если строка — не число. Подходит, когда неверная строка означает ошибку программы.
- `TryParse` возвращает `bool` и кладёт результат в `out`-параметр. Подходит для ввода пользователя, где ошибка — обычное дело.

```csharp
if (int.TryParse(input, out int age))
    Console.WriteLine($"Через год вам {age + 1}");
else
    Console.WriteLine("Введите число");
```

Если разбор не удался, в `out`-переменной будет `0`, а не старое значение.

### Сравнение строк

Сравнение тоже зависит от культуры. У `string.Equals`, `StartsWith`, `IndexOf`, `Contains` есть перегрузки с параметром `StringComparison`:

| Значение | Что делает | Когда |
|---|---|---|
| `Ordinal` | сравнивает коды символов один в один | идентификаторы, ключи, пути, протоколы |
| `OrdinalIgnoreCase` | то же, без учёта регистра | email, логины, заголовки HTTP |
| `CurrentCulture` | по правилам языка пользователя | сортировка списка для человека |

```csharp
bool same = string.Equals("ADMIN", "admin", StringComparison.OrdinalIgnoreCase);  // True
```

Почему не `a.ToLower() == b.ToLower()`? Во-первых, это две лишних строки в памяти. Во-вторых, `ToLower` зависит от культуры. Знаменитый пример — турецкий язык: там у буквы `I` строчная пара `ı` (без точки), и `"FILE".ToLower()` на турецкой системе даёт не `"file"`. Код, который сравнивал команды через `ToLower`, ломался у турецких пользователей.

```quiz
id: parse-culture
type: output
prompt: Что выведет код?
code: |
  using System.Globalization;

  var ru = new CultureInfo("ru-RU");
  var inv = CultureInfo.InvariantCulture;
  double a = double.Parse("2,5", ru);
  double b = double.Parse("2.5", inv);
  Console.WriteLine((a + b).ToString(inv));
answer: "5"
explain: |
  Обе строки разобраны со своей культурой и дают 2.5. Сумма 5 выводится без дробной части, потому что она нулевая.
variants:
  - code: |
      using System.Globalization;

      var inv = CultureInfo.InvariantCulture;
      double a = double.Parse("1,000", inv);
      Console.WriteLine(a.ToString(inv));
    answer: "1000"
    explain: |
      В инвариантной культуре запятая — разделитель тысяч, а не дробной части. Поэтому `"1,000"` — это тысяча.
```

```quiz
id: tryparse-result
type: output
prompt: Что выведет код?
code: |
  int total = 0;
  foreach (var s in new[] { "10", "x", "5", "" })
  {
      if (int.TryParse(s, out int n))
          total += n;
  }
  Console.WriteLine(total);
answer: "15"
explain: |
  `TryParse` возвращает `true` только для "10" и "5". Для "x" и пустой строки он возвращает `false`, и сумма не меняется.
variants:
  - code: |
      int bad = 0;
      foreach (var s in new[] { "1", "2.5", "-3", "abc" })
      {
          if (!int.TryParse(s, out _))
              bad++;
      }
      Console.WriteLine(bad);
    answer: "2"
    explain: |
      "1" и "-3" — целые числа. "2.5" не целое, "abc" не число вовсе. Не разобрались две строки.
```

```quiz
id: ordinal-compare
type: choice
prompt: Как правильно сравнить два email без учёта регистра?
options:
  - "`string.Equals(a, b, StringComparison.OrdinalIgnoreCase)`"
  - "`a.ToLower() == b.ToLower()`"
  - "`a == b`"
  - "`a.CompareTo(b) == 0`"
answer: 0
explain: |
  `OrdinalIgnoreCase` не создаёт новых строк и не зависит от языка системы. `ToLower` создаёт копии и на некоторых культурах меняет буквы неожиданно. `==` и `CompareTo` учитывают регистр.
```

:::level middle

### Культура потока и сервера

Текущая культура принадлежит **потоку**: `CultureInfo.CurrentCulture` можно задать для потока или для всего приложения через `CultureInfo.DefaultThreadCurrentCulture`. В веб-приложении культуру обычно выбирают для каждого запроса (заголовок `Accept-Language`, настройка пользователя).

Режим `InvariantGlobalization` в `.csproj` убирает данные о культурах из приложения (меньше размер, быстрее старт в Docker). Тогда любая культура ведёт себя как инвариантная, а `new CultureInfo("ru-RU")` бросает исключение или возвращает инвариантную, в зависимости от настроек. Это частый сюрприз при переезде в контейнер.

### Анализаторы

Анализатор CA1305 предупреждает о вызовах `ToString`, `Parse`, `string.Format` без явной культуры, а CA1309/CA1310 — о сравнении строк без `StringComparison`. В командах их часто включают, чтобы такие ошибки ловились при сборке.

```quiz
id: thread-culture
type: choice
level: middle
prompt: "Сервис вызывает `price.ToString()` без культуры. На разных серверах в логах то `1.5`, то `1,5`. Почему?"
options:
  - "Используется текущая культура потока, а она зависит от настроек сервера"
  - "double на разных процессорах хранится по-разному"
  - "ToString выбирает разделитель случайно"
  - "Разные версии .NET округляют по-разному"
answer: 0
explain: |
  Без явной культуры берётся `CurrentCulture`, а она приходит из системы. Для логов и обмена данными передают `CultureInfo.InvariantCulture`.
```

:::

::::

::::practice

```quiz
id: receipt-task
type: code
lang: csharp
prompt: |
  Допишите метод `Line`, который делает строку чека в инвариантной культуре: название, выровненное влево в поле ширины 10, потом количество, выровненное вправо в поле ширины 3, потом `" x "`, потом цена с двумя знаками после точки.
  Пример: `Line("Чай", 2, 45.5m)` → `"Чай         2 x 45.50"`.
starter: |
  using System.Globalization;

  public static class Receipt
  {
      public static string Line(string name, int count, decimal price)
      {
      }
  }
tests: |
  Assert.Equal("Чай         2 x 45.50", Receipt.Line("Чай", 2, 45.5m));
  Assert.Equal("Хлеб       10 x 3.00", Receipt.Line("Хлеб", 10, 3m));
  Assert.Equal("Сыр       100 x 1234.57", Receipt.Line("Сыр", 100, 1234.567m));
solution: |
  using System.Globalization;

  public static class Receipt
  {
      public static string Line(string name, int count, decimal price) =>
          string.Format(CultureInfo.InvariantCulture, "{0,-10}{1,3} x {2:F2}", name, count, price);
  }
explain: |
  `string.Format` с культурой первым аргументом позволяет задать её один раз для всей строки. `{0,-10}` — поле шириной 10 с выравниванием влево, `{1,3}` — ширина 3 вправо, `{2:F2}` — две цифры после точки. Подошла бы и интерполяция с `FormattableString.Invariant($"...")`.
variants:
  - prompt: |
      Допишите метод `Row`, который делает строку таблицы в инвариантной культуре: имя, выровненное влево в поле ширины 8, потом `"|"`, потом процент выполнения в формате `P0` (0.5 → `"50 %"`), выровненный вправо в поле ширины 6.
      Пример: `Row("Анна", 0.5)` → `"Анна    |  50 %"`.
    starter: |
      using System.Globalization;

      public static class Report
      {
          public static string Row(string name, double done)
          {
          }
      }
    tests: |
      Assert.Equal("Анна    |  50 %", Report.Row("Анна", 0.5));
      Assert.Equal("Борис   | 100 %", Report.Row("Борис", 1));
      Assert.Equal("Вера    |   8 %", Report.Row("Вера", 0.076));
    solution: |
      using System.Globalization;

      public static class Report
      {
          public static string Row(string name, double done) =>
              string.Format(CultureInfo.InvariantCulture, "{0,-8}|{1,6:P0}", name, done);
      }
    explain: |
      Ширину и формат можно сочетать: `{1,6:P0}`. `P0` сам умножает на 100 и округляет: 0.076 → 8 %.
```

```quiz
id: csv-task
type: code
lang: csharp
prompt: |
  Допишите метод `SumPrices`. Он получает строки CSV вида `"название;цена"`, где цена записана с точкой (`"12.5"`). Верните сумму цен как `decimal`. Строки, в которых цена не разбирается или нет `;`, пропускайте. Результат не должен зависеть от культуры системы.
starter: |
  using System.Globalization;

  public static class Csv
  {
      public static decimal SumPrices(IEnumerable<string> lines)
      {
      }
  }
tests: |
  var prev = System.Globalization.CultureInfo.CurrentCulture;
  var comma = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
  comma.NumberFormat.NumberDecimalSeparator = ",";
  comma.NumberFormat.NumberGroupSeparator = ".";
  System.Globalization.CultureInfo.CurrentCulture = comma;
  try
  {
      Assert.Equal(15.75m, Csv.SumPrices(new[] { "чай;12.5", "соль;3.25" }));
      Assert.Equal(10m, Csv.SumPrices(new[] { "хлеб;10", "плохо;abc", "без цены" }));
      Assert.Equal(0m, Csv.SumPrices(new string[0]));
  }
  finally
  {
      System.Globalization.CultureInfo.CurrentCulture = prev;
  }
solution: |
  using System.Globalization;

  public static class Csv
  {
      public static decimal SumPrices(IEnumerable<string> lines)
      {
          decimal sum = 0;
          foreach (var line in lines)
          {
              var parts = line.Split(';');
              if (parts.Length != 2)
                  continue;

              if (decimal.TryParse(parts[1], NumberStyles.Number, CultureInfo.InvariantCulture, out var price))
                  sum += price;
          }
          return sum;
      }
  }
explain: |
  Тест специально ставит культуру с запятой в дробях и точкой между тысячами: без `CultureInfo.InvariantCulture` строка `"12.5"` не разобралась бы как 12,5. `TryParse` пропускает плохие строки без исключений.
variants:
  - prompt: |
      Допишите метод `MaxTemperature`. Он получает строки вида `"город=температура"`, где температура записана с точкой (`"-3.5"`). Верните максимальную температуру как `double` или `null`, если ни одна строка не разобралась. Результат не должен зависеть от культуры системы.
    starter: |
      using System.Globalization;

      public static class Weather
      {
          public static double? MaxTemperature(IEnumerable<string> lines)
          {
          }
      }
    tests: |
      var prev = System.Globalization.CultureInfo.CurrentCulture;
      var comma = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
      comma.NumberFormat.NumberDecimalSeparator = ",";
      comma.NumberFormat.NumberGroupSeparator = ".";
      System.Globalization.CultureInfo.CurrentCulture = comma;
      try
      {
          Assert.Equal(4.5, Weather.MaxTemperature(new[] { "Омск=-3.5", "Сочи=4.5", "Тверь=1" }));
          Assert.Equal(-1.25, Weather.MaxTemperature(new[] { "Пермь=-1.25", "ошибка", "Тула=холодно" }));
          Assert.Null(Weather.MaxTemperature(new[] { "x" }));
      }
      finally
      {
          System.Globalization.CultureInfo.CurrentCulture = prev;
      }
    solution: |
      using System.Globalization;

      public static class Weather
      {
          public static double? MaxTemperature(IEnumerable<string> lines)
          {
              double? max = null;
              foreach (var line in lines)
              {
                  var parts = line.Split('=');
                  if (parts.Length != 2)
                      continue;

                  if (double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var t)
                      && (max is null || t > max))
                      max = t;
              }
              return max;
          }
      }
    explain: |
      `double?` честно говорит, что результата может не быть. `NumberStyles.Float` разрешает знак минус и точку, а инвариантная культура делает разбор одинаковым на любой машине.
```

::::

::::traps

- **`ToString()` и `Parse` без культуры** зависят от машины. Для файлов, JSON и логов — `CultureInfo.InvariantCulture`.
- **`MM` — месяц, `mm` — минуты.** `HH` — 24 часа, `hh` — 12.
- **`P` сам умножает на 100.**
- **`F2` у `double` округляет неточно** из-за двоичного хранения. Деньги — в `decimal`.
- **`ToLower() == ToLower()`** для сравнения создаёт лишние строки и зависит от культуры. Нужен `StringComparison.OrdinalIgnoreCase`.
- **Неудачный `TryParse` пишет в `out` значение по умолчанию**, а не оставляет старое.

::::

::::summary

```quiz
id: formatting-recall
type: recall
prompt: Как в .NET форматировать числа и даты, при чём здесь культура и как правильно разбирать и сравнивать строки?
answer: |
  **Форматы:** после двоеточия в интерполяции или в `ToString`. Стандартные: `F2` (знаки после запятой), `N2` (с разделителем тысяч), `D3` (нули слева у целых), `P` (процент, умножает на 100), `C` (валюта), `X` (hex). Свои: `0` — обязательная цифра, `#` — необязательная. Ширина поля: `{x,10}` вправо, `{x,-10}` влево.
  **Культура (`CultureInfo`):** разделители, валюта, даты, регистр. Без указания берётся `CurrentCulture` из системы — результат разный на разных машинах. Для человека — его культура, для программы (CSV, JSON, логи) — `InvariantCulture`. Даты: `yyyy-MM-dd HH:mm`, обмен — ISO 8601 (`"O"`).
  **Разбор:** `Parse` бросает `FormatException`, `TryParse` возвращает `bool`; данные извне разбирают с явной культурой.
  **Сравнение:** `StringComparison.Ordinal`/`OrdinalIgnoreCase` для ключей, email, протоколов; `CurrentCulture` — для сортировки для человека. Не `ToLower() ==` (лишние строки, турецкая `i`).
  **Middle:** культура принадлежит потоку; `InvariantGlobalization` в контейнерах; анализаторы CA1305, CA1309.
```

::::

::::test

```quiz
id: test-format-n
type: output
part: "Строки формата"
prompt: Что выведет код?
code: |
  using System.Globalization;

  Console.WriteLine(1234567.891.ToString("N1", CultureInfo.InvariantCulture));
answer: "1,234,567.9"
explain: |
  `N1` добавляет разделитель тысяч и оставляет одну цифру после точки, округляя: .891 → .9. В инвариантной культуре тысячи разделяются запятой.
```

```quiz
id: test-format-p
type: choice
part: "Строки формата"
prompt: "Переменная `rate` равна 25 (уже проценты). Что выведет `rate.ToString(\"P0\", CultureInfo.InvariantCulture)`?"
options:
  - "2,500 %"
  - "25 %"
  - "0 %"
  - "0.25 %"
answer: 0
explain: |
  Формат `P` умножает число на 100. Для 25 получится 2500, а `P` в инвариантной культуре добавляет разделитель тысяч. Для процентов `P` ожидает долю: 0.25.
```

```quiz
id: test-custom-format
type: output
part: "Строки формата"
prompt: Что выведет код?
code: |
  using System.Globalization;

  var inv = CultureInfo.InvariantCulture;
  Console.WriteLine(3.ToString("00", inv) + " " + 3.456.ToString("0.0", inv) + " " + 3.0.ToString("#.##", inv));
answer: "03 3.5 3"
explain: |
  `00` — две обязательные цифры. `0.0` — одна цифра после точки с округлением. `#.##` не пишет незначащие нули, поэтому 3.0 выводится как 3.
variants:
  - code: |
      using System.Globalization;

      var inv = CultureInfo.InvariantCulture;
      Console.WriteLine(42.ToString("0000", inv) + " " + 0.75.ToString("0.000", inv) + " " + 12.4.ToString("#", inv));
    answer: "0042 0.750 12"
    explain: |
      `0000` — четыре обязательные цифры. `0.000` — три цифры после точки. `#` без дробной части округляет 12.4 до целого: 12.
```

```quiz
id: test-align
type: output
part: "Строки формата"
prompt: Что выведет код?
code: |
  Console.WriteLine($"<{7,3}><{7,-3}>");
answer: "<  7><7  >"
explain: |
  Поле шириной 3. Положительная ширина — число прижато вправо, отрицательная — влево. Остальное заполнено пробелами.
```

```quiz
id: test-current-culture
type: choice
part: "Культура: числа и даты"
prompt: "Какой культурой пользуется `1.5.ToString()` без аргументов?"
options:
  - "Текущей культурой потока, которая по умолчанию берётся из настроек системы"
  - "Всегда инвариантной"
  - "Всегда американской"
  - "Культурой, в которой написан исходный код"
answer: 0
explain: |
  Без явной культуры используется `CultureInfo.CurrentCulture`. Поэтому один и тот же код даёт «1,5» на русской системе и «1.5» на английской.
```

```quiz
id: test-invariant-file
type: choice
part: "Культура: числа и даты"
prompt: "Приложение пишет координаты в CSV через `x.ToString()` и читает обратно через `double.Parse(text)`. У разработчика всё работает, у коллеги из Германии координаты читаются неправильно. Как исправить?"
options:
  - "И при записи, и при чтении передавать CultureInfo.InvariantCulture"
  - "Хранить координаты в int"
  - "Заменять запятые на точки только при чтении"
  - "Переустановить .NET у коллеги"
answer: 0
explain: |
  Файл читает программа, значит, запись числа должна быть одинаковой везде. Инвариантная культура при записи и при разборе это гарантирует.
```

```quiz
id: test-mm
type: find-bug
part: "Культура: числа и даты"
prompt: Метод должен выводить дату в виде «2025-03-07». В какой строке ошибка?
code: |
  static string IsoDate(DateTime d)
  {
      string pattern = "yyyy-mm-dd";
      return d.ToString(pattern);
  }
answer: 3
explain: |
  `mm` в шаблоне — это минуты, а не месяц. Месяц пишется `MM`: `"yyyy-MM-dd"`.
```

```quiz
id: test-date-parts
type: output
part: "Культура: числа и даты"
prompt: Что выведет код?
code: |
  var d = new DateTime(2025, 7, 1, 18, 5, 0);
  Console.WriteLine(d.ToString("dd/MM HH:mm", System.Globalization.CultureInfo.InvariantCulture));
answer: "01/07 18:05"
explain: |
  `dd` — день, `MM` — месяц, `HH` — часы 0–23, `mm` — минуты. В инвариантной культуре `/` выводится как косая черта.
```

```quiz
id: test-parse-exception
type: output
part: "Разбор строк и сравнение"
prompt: Что выведет код?
code: |
  try
  {
      int n = int.Parse("12a");
      Console.WriteLine(n);
  }
  catch (FormatException)
  {
      Console.WriteLine("не число");
  }
answer: "не число"
explain: |
  `Parse` бросает `FormatException`, если строка не является числом целиком. Для ввода пользователя удобнее `TryParse`.
```

```quiz
id: test-tryparse-out
type: output
part: "Разбор строк и сравнение"
prompt: Что выведет код?
code: |
  int value = 99;
  bool ok = int.TryParse("abc", out value);
  Console.WriteLine($"{ok} {value}");
answer: "False 0"
explain: |
  Неудачный `TryParse` возвращает `false` и записывает в `out` значение по умолчанию — 0. Старое значение 99 теряется.
```

```quiz
id: test-compare
type: output
part: "Разбор строк и сравнение"
prompt: Что выведет код?
code: |
  string a = "Admin", b = "admin";
  Console.WriteLine(a.Equals(b) + " " + a.Equals(b, StringComparison.OrdinalIgnoreCase) + " " + a.StartsWith("AD", StringComparison.Ordinal));
answer: "False True False"
explain: |
  Обычный `Equals` учитывает регистр. `OrdinalIgnoreCase` — нет. `Ordinal` в `StartsWith` сравнивает коды символов: «Ad» и «AD» разные.
```

```quiz
id: test-tolower
type: multi
part: "Разбор строк и сравнение"
prompt: Чем сравнение `a.ToLower() == b.ToLower()` хуже, чем `string.Equals(a, b, StringComparison.OrdinalIgnoreCase)`?
options:
  - "Создаются две лишние строки"
  - "Результат ToLower зависит от культуры системы"
  - "ToLower бросает исключение для строк с цифрами"
  - "== для строк сравнивает ссылки, а не содержимое"
answer: [0, 1]
explain: |
  Строки неизменяемы, поэтому `ToLower` создаёт новые объекты. И он зависит от культуры: в турецкой `I` в нижнем регистре — `ı`. `==` для строк сравнивает содержимое, а цифры `ToLower` просто оставляет.
```

```quiz
id: test-thread-culture
type: choice
part: "Разбор строк и сравнение"
level: middle
prompt: "Приложение в Docker-образе с включённым InvariantGlobalization. Что важно помнить о культурах?"
options:
  - "Данных о культурах нет: форматирование по русским правилам работать не будет"
  - "Все культуры будут работать как обычно, просто медленнее"
  - "Приложение не запустится"
  - "Текущей культурой станет русская"
answer: 0
explain: |
  `InvariantGlobalization` убирает данные ICU, чтобы образ был меньше. Тогда все культуры ведут себя как инвариантная, а создание конкретной культуры может бросить исключение.
```

```quiz
id: test-analyzer
type: choice
part: "Разбор строк и сравнение"
level: middle
prompt: Как в команде заранее ловить вызовы ToString и Parse без явной культуры?
options:
  - "Включить анализатор CA1305 и считать его предупреждения ошибками"
  - "Писать юнит-тесты на каждый вызов ToString"
  - "Запретить double в проекте"
  - "Запускать приложение только на серверах с английской системой"
answer: 0
explain: |
  CA1305 подсвечивает вызовы, зависящие от текущей культуры. С `TreatWarningsAsErrors` такие места не пройдут сборку.
```

::::
