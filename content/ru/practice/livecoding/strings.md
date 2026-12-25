---
id: practice.livecoding.strings
title: Задачи на строки
level: junior
tracks: [backend, fullstack]
minutes: 50
order: 2
requires: [practice.livecoding.approach]
quickCheck: [char-digit, sb-why, decode-stack, split-empty]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-digit
type: output
prompt: Что выведет код?
code: |
  char c = '7';
  Console.WriteLine(c + 1);
answer: "56"
explain: |
  `char` при сложении с `int` превращается в свой числовой код: у `'7'` он 55. Чтобы получить цифру как число, пишут `c - '0'`.
```

::::

::::part Разбор строки по символам

### Строка — массив символов только для чтения

Почти все задачи на строки решаются одним проходом по символам: `for (int i = 0; i < s.Length; i++)` или `foreach (char c in s)`. Строка неизменяемая: `s[0] = 'x'` не скомпилируется, а каждая «правка» (`Replace`, `+`, `Substring`) создаёт новую строку.

### Символ как число

`char` хранит код символа в UTF-16, поэтому с ним работает арифметика:

```csharp
int digit = '7' - '0';                // 7: коды цифр идут подряд
int index = 'c' - 'a';                // 2: номер буквы в алфавите
char next = (char)('a' + 3);          // 'd'
bool isDigit = c >= '0' && c <= '9';  // только ASCII-цифры
```

`char.IsDigit`, `char.IsLetter`, `char.IsWhiteSpace` понимают Юникод: `char.IsDigit('٣')` (арабская цифра 3) — `true`, хотя `'٣' - '0'` не даст 3. В задачах, где ожидаются только ASCII-цифры, честнее проверять диапазон `'0'..'9'`.

### Число из строки вручную

Классическая задача — разобрать число без `int.Parse`. Каждая следующая цифра сдвигает накопленное значение на разряд:

```csharp
int value = 0;
foreach (char c in "472")
    value = value * 10 + (c - '0');  // 4 → 47 → 472
```

Спросите про знак, пробелы и переполнение: для `int` проверка `value > (int.MaxValue - d) / 10` до умножения или `checked`.

### StringBuilder для сборки результата

Сложение строк в цикле копирует уже накопленное каждый раз: n добавлений — O(n²) символов копирования. `StringBuilder` держит растущий буфер, и добавление в среднем O(1):

```csharp
var sb = new StringBuilder();
foreach (char c in s)
    if (!char.IsWhiteSpace(c))
        sb.Append(char.ToLowerInvariant(c));
return sb.ToString();
```

### Счётчик символов

Если алфавит маленький и известен (латиница, цифры), вместо `Dictionary<char, int>` удобен массив: `var counts = new int[26]; counts[c - 'a']++;`. Он быстрее и сразу показывает интервьюеру, что вы думаете о памяти. Если символы любые — словарь.

```quiz
id: char-digit
type: choice
prompt: "Как получить число 7 из символа '7'?"
options:
  - "'7' - '0'"
  - "(int)'7'"
  - "'7' + 0"
  - "char.GetNumber('7')"
answer: 0
explain: |
  Коды цифр в таблице идут подряд, поэтому разность с `'0'` даёт значение цифры. `(int)'7'` — это код символа, 55.
variants:
  - prompt: "Что даёт выражение 'e' - 'a'?"
    options:
      - "4: номер буквы e, если считать a нулевой"
      - "Строку \"e-a\""
      - "Ошибку компиляции"
      - "101"
    explain: |
      Разность двух `char` — `int`. Латинские буквы идут подряд, поэтому так считают индекс буквы для массива на 26 элементов.
```

```quiz
id: sb-why
type: choice
prompt: "Почему в цикле на 100 000 итераций строку собирают через StringBuilder, а не через +=?"
options:
  - "Каждый += создаёт новую строку и копирует всё накопленное — суммарно O(n²); StringBuilder дописывает в буфер"
  - "+= не работает в цикле"
  - "StringBuilder потокобезопасен"
  - "+= меняет исходную строку, а это запрещено"
answer: 0
explain: |
  Строка неизменяема, поэтому «дописать» к ней можно только созданием новой строки.
```

```quiz
id: parse-out
type: output
prompt: Что выведет код?
code: |
  int value = 0;
  foreach (char c in "3a2")
  {
      if (c >= '0' && c <= '9')
          value = value * 10 + (c - '0');
  }
  Console.WriteLine(value);
answer: "32"
explain: |
  Буква пропускается, цифры 3 и 2 собираются в 32.
variants:
  - code: |
      int value = 0;
      foreach (char c in "105")
          value = value * 10 + (c - '0');
      Console.WriteLine(value * 2);
    answer: "210"
    explain: |
      1 → 10 → 105, затем умножение на 2.
```

```quiz
id: count-array
type: fill
prompt: Допишите подсчёт строчных латинских букв массивом.
code: |
  var counts = new int[26];
  foreach (char c in word)
      counts[____]++;
answer: ["c - 'a'", "c-'a'"]
explain: |
  `'a'` получает индекс 0, `'z'` — 25.
```

::::

::::part Стек и состояние при разборе

### Когда нужен стек

Если в строке есть **вложенность** — скобки, теги, конструкции вида `3[ab]` — нужен стек: открывающий элемент кладут, закрывающий снимает последний. Рекурсия делает то же самое неявно, через стек вызовов.

### Разбор `3[a2[c]]`

Задача: развернуть `3[a2[c]]` в `accaccacc`. Идём по символам и держим текущую строку и текущее число:

- цифра — дописываем к числу (`k = k * 10 + d`: число может быть многозначным);
- `[` — кладём в стек пару (строка до скобки, число) и начинаем новую строку;
- буква — дописываем в текущую строку;
- `]` — снимаем пару и получаем `prev + current × k`.

```text
3[a2[c]]
'3'  k=3
'['  стек: ("",3)          cur=""
'a'                        cur="a"
'2'  k=2
'['  стек: ("",3) ("a",2)  cur=""
'c'                        cur="c"
']'  снять ("a",2)         cur="a"+"cc"="acc"
']'  снять ("",3)          cur=""+"acc"×3
```

### Состояние вместо флагов

В задачах «разбить строку на токены», «посчитать слова», «разобрать CSV с кавычками» удобно явно держать **состояние**: внутри слова или между словами, внутри кавычек или нет. Один `bool inQuotes` и проход по символам понятнее цепочки `Split` и `Replace`, которые ломаются на краевых случаях: `Split(',')` разорвёт `"Иванов, Иван"` внутри кавычек.

### Два указателя по строке

Палиндромы, сравнение с конца, удаление символов на месте — указатели с двух концов или «читаем — пишем» в `char[]`. Строку для этого превращают в массив: `var chars = s.ToCharArray();`, а в конце `new string(chars, 0, length)`.

```quiz
id: decode-stack
type: choice
prompt: "Какая структура данных естественна для разворачивания строки вида 2[a3[b]]?"
options:
  - "Стек: на [ запоминаем строку и число, на ] снимаем и повторяем"
  - "Очередь"
  - "HashSet"
  - "Отсортированный список"
answer: 0
explain: |
  Скобки вложены, и закрывающая относится к последней открытой — это поведение стека (или рекурсии).
variants:
  - prompt: "Какая структура данных нужна, чтобы проверить, что HTML-теги вида <b><i></i></b> правильно вложены?"
    options:
      - "Стек открытых тегов: закрывающий должен совпасть с вершиной"
      - "Словарь количества тегов"
      - "Очередь"
      - "Массив, отсортированный по имени"
    explain: |
      Подсчёт количества не ловит `<b><i></b></i>`: число открытых и закрытых совпадает, а вложенность неверна.
```

```quiz
id: multi-digit
type: choice
prompt: "Решение для k[строка] работает на 3[a], но ломается на 12[a]. Какая ошибка вероятнее всего?"
options:
  - "Число берётся из одной цифры, а не накапливается: k = k * 10 + d"
  - "Неправильно работает StringBuilder"
  - "Нельзя использовать стек"
  - "Строка слишком длинная"
answer: 0
explain: |
  Многозначные числа — частый краевой случай во всех задачах разбора.
```

```quiz
id: split-quotes
type: choice
prompt: "Почему line.Split(',') не подходит для разбора CSV-строки a,\"b,c\",d?"
options:
  - "Запятая внутри кавычек разорвёт поле \"b,c\" на два; нужен проход по символам с флагом «внутри кавычек»"
  - "Split не работает с запятыми"
  - "Split возвращает List, а нужен массив"
  - "Подходит, это правильный способ"
answer: 0
explain: |
  Для настоящего CSV берут библиотеку, но на собеседовании ждут ручной разбор с состоянием.
```

```quiz
id: decode-out
type: input
prompt: "Метод Decode разворачивает конструкции k[...] (повторить текст k раз). Сколько символов в результате Decode(\"2[a3[b]]\")?"
answer: "8"
explain: |
  Внутри: `a` + `bbb` = `abbb`, 4 символа; повторить 2 раза — 8.
```

::::

::::part Слова и форматирование

### Split и пустые элементы

`"a  b".Split(' ')` вернёт три элемента: `"a"`, `""`, `"b"` — между двумя пробелами пустая строка. Для слов почти всегда нужно:

```csharp
var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
```

Если разделители — любые пробельные символы (табуляция, перевод строки), `text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)` или проход с `char.IsWhiteSpace`.

### Регистр и культура

`ToLower()` зависит от текущей культуры: в турецкой `"I".ToLower()` — это `ı` без точки. Для сравнения ключей и форматов используют `ToLowerInvariant()` или `string.Equals(a, b, StringComparison.OrdinalIgnoreCase)`. На собеседовании достаточно сказать: «Сравниваю без учёта регистра через `OrdinalIgnoreCase`, чтобы не зависеть от культуры».

### Преобразование стилей имён

`camelCase` → `snake_case`, `snake_case` → `PascalCase` — частая разминка. Проход по символам: перед заглавной буквой (кроме первой) ставим `_`, всё приводим к нижнему регистру. Уточните, что делать с аббревиатурами (`HTTPServer` → `http_server` или `h_t_t_p_server`?) и цифрами.

### Перенос по ширине

«Разбить текст на строки не длиннее `width`, не разрывая слова» — проверка аккуратности: копим слова в текущую строку, пока следующая с пробелом помещается; иначе закрываем строку. Краевые случаи: слово длиннее ширины, пустой текст, несколько пробелов подряд.

### Сравнение строк по частям

Версии `"1.10"` и `"1.9"`, имена файлов `file2` и `file10` — строковое сравнение даёт неверный порядок, потому что сравнивает посимвольно: `'1' < '9'`. Числовые части нужно сравнивать как числа.

:::level middle

### Span вместо подстрок

`Substring` и `Split` создают новые строки — на больших объёмах это лишние выделения памяти. `ReadOnlySpan<char>` — окно в исходную строку без копирования:

```csharp
ReadOnlySpan<char> span = line.AsSpan();
int comma = span.IndexOf(',');
int id = int.Parse(span[..comma]);  // без новой строки
```

На собеседовании это хороший ответ на «как ускорить разбор файла на миллионы строк»: span, отказ от `Split`, разбор чисел из span.

```quiz
id: span-why
type: choice
prompt: "Чем разбор через ReadOnlySpan<char> выгоднее, чем через Split и Substring, на файле в миллионы строк?"
options:
  - "Span ссылается на часть исходной строки без копирования, поэтому нет миллионов временных строк для сборщика мусора"
  - "Span быстрее, потому что многопоточный"
  - "Split не работает на больших файлах"
  - "Span автоматически сжимает строку"
answer: 0
explain: |
  Меньше выделений — меньше работы сборщику мусора. Сама логика разбора остаётся той же.
```

:::

```quiz
id: split-empty
type: output
prompt: Что выведет код?
code: |
  var parts = "a,,b,".Split(',');
  Console.WriteLine(parts.Length);
answer: "4"
explain: |
  Между двумя запятыми и после последней запятой — пустые строки: `"a"`, `""`, `"b"`, `""`. С `StringSplitOptions.RemoveEmptyEntries` осталось бы 2.
variants:
  - code: |
      var parts = " a  b ".Split(' ', StringSplitOptions.RemoveEmptyEntries);
      Console.WriteLine(parts.Length);
    answer: "2"
    explain: |
      Пустые элементы от лишних пробелов отброшены, остались `"a"` и `"b"`.
```

```quiz
id: ignore-case
type: choice
prompt: "Как сравнить два кода валют без учёта регистра так, чтобы результат не зависел от культуры компьютера?"
options:
  - "string.Equals(a, b, StringComparison.OrdinalIgnoreCase)"
  - "a.ToLower() == b.ToLower()"
  - "a.Length == b.Length"
  - "a.CompareTo(b) == 0"
answer: 0
explain: |
  `ToLower()` использует текущую культуру и создаёт две новые строки. Ordinal-сравнение сравнивает коды символов без правил языка.
```

```quiz
id: snake-out
type: output
prompt: Что выведет код?
code: |
  var sb = new StringBuilder();
  foreach (char c in "userId")
  {
      if (char.IsUpper(c))
          sb.Append('_');
      sb.Append(char.ToLowerInvariant(c));
  }
  Console.WriteLine(sb);
answer: "user_id"
explain: |
  Перед заглавной `I` добавляется подчёркивание, сама буква становится строчной.
variants:
  - code: |
      var sb = new StringBuilder();
      foreach (char c in "OrderLine")
      {
          if (char.IsUpper(c))
              sb.Append('_');
          sb.Append(char.ToLowerInvariant(c));
      }
      Console.WriteLine(sb);
    answer: "_order_line"
    explain: |
      Первая буква тоже заглавная, поэтому строка начинается с `_`. Правильная версия ставит подчёркивание только при `sb.Length > 0`.
```

::::

::::practice

```quiz
id: decode-task
type: code
lang: csharp
prompt: |
  Допишите метод `Decode`: он разворачивает строку, где `k[текст]` означает «повторить текст k раз». Конструкции могут быть вложенными, число бывает многозначным, буквы вне скобок остаются как есть. Пример: `"3[a2[c]]"` → `"accaccacc"`, `"ab2[x]y"` → `"abxxy"`. Вход всегда корректен.
starter: |
  public static class Codec
  {
      public static string Decode(string s)
      {
      }
  }
tests: |
  Assert.Equal("accaccacc", Codec.Decode("3[a2[c]]"));
  Assert.Equal("abxxy", Codec.Decode("ab2[x]y"));
  Assert.Equal("aaabcbc", Codec.Decode("3[a]2[bc]"));
  Assert.Equal(new string('z', 12), Codec.Decode("12[z]"));
  Assert.Equal("plain", Codec.Decode("plain"));
  Assert.Equal("", Codec.Decode(""));
  Assert.Equal("xyyxyyxyy" + "q", Codec.Decode("3[x2[y]]q"));
solution: |
  public static class Codec
  {
      public static string Decode(string s)
      {
          var stack = new Stack<(StringBuilder Prefix, int Count)>();
          var current = new StringBuilder();
          int count = 0;
          foreach (char c in s)
          {
              if (c >= '0' && c <= '9')
              {
                  count = count * 10 + (c - '0');
              }
              else if (c == '[')
              {
                  stack.Push((current, count));
                  current = new StringBuilder();
                  count = 0;
              }
              else if (c == ']')
              {
                  var (prefix, times) = stack.Pop();
                  string part = current.ToString();
                  for (int i = 0; i < times; i++)
                      prefix.Append(part);
                  current = prefix;
              }
              else
              {
                  current.Append(c);
              }
          }
          return current.ToString();
      }
  }
explain: |
  Стек хранит то, что было собрано до открывающей скобки, и число повторов. На `]` внутренняя часть повторяется и дописывается к сохранённому префиксу. Число накапливается по цифрам, поэтому `12[z]` работает. Время — пропорционально длине результата.
variants:
  - prompt: |
      Допишите метод `RomanToInt`: он переводит римское число (`I`=1, `V`=5, `X`=10, `L`=50, `C`=100, `D`=500, `M`=1000) в обычное. Если меньший знак стоит перед большим, он вычитается: `IV` = 4, `XC` = 90. Пустая строка или неизвестный символ — `FormatException`.
    starter: |
      public static class Roman
      {
          public static int RomanToInt(string s)
          {
          }
      }
    tests: |
      Assert.Equal(3, Roman.RomanToInt("III"));
      Assert.Equal(4, Roman.RomanToInt("IV"));
      Assert.Equal(58, Roman.RomanToInt("LVIII"));
      Assert.Equal(1994, Roman.RomanToInt("MCMXCIV"));
      Assert.Equal(3999, Roman.RomanToInt("MMMCMXCIX"));
      Assert.Throws<FormatException>(() => Roman.RomanToInt("XZ"));
      Assert.Throws<FormatException>(() => Roman.RomanToInt(""));
    solution: |
      public static class Roman
      {
          private static int Value(char c) => c switch
          {
              'I' => 1,
              'V' => 5,
              'X' => 10,
              'L' => 50,
              'C' => 100,
              'D' => 500,
              'M' => 1000,
              _ => throw new FormatException($"Неизвестный символ {c}"),
          };

          public static int RomanToInt(string s)
          {
              if (s.Length == 0)
                  throw new FormatException("Пустая строка");

              int total = 0;
              for (int i = 0; i < s.Length; i++)
              {
                  int value = Value(s[i]);
                  if (i + 1 < s.Length && value < Value(s[i + 1]))
                      total -= value;
                  else
                      total += value;
              }
              return total;
          }
      }
    explain: |
      Знак вычитается, если следующий больше: в `MCMXCIV` вычитаются `C` (перед `M`), `X` (перед `C`) и `I` (перед `V`). Один проход, O(n). `switch`-выражение с `_ => throw` сразу обрабатывает неизвестный символ.
```

```quiz
id: wrap-task
type: code
lang: csharp
prompt: |
  Допишите метод `Wrap`: он разбивает текст на строки длиной не больше `width`, не разрывая слова. Слова разделены одним или несколькими пробелами; в результате между словами одной строки ровно один пробел. Слово длиннее `width` стоит на отдельной строке целиком. Пустой текст — пустой список.
starter: |
  public static class Texts
  {
      public static List<string> Wrap(string text, int width)
      {
      }
  }
tests: |
  Assert.Equal(new List<string> { "the quick", "brown fox", "jumps" }, Texts.Wrap("the quick brown fox jumps", 10));
  Assert.Equal(new List<string> { "a b", "c" }, Texts.Wrap("  a   b c ", 3));
  Assert.Equal(new List<string> { "hi", "elephant", "ok" }, Texts.Wrap("hi elephant ok", 4));
  Assert.Equal(new List<string> { "one two" }, Texts.Wrap("one two", 7));
  Assert.Equal(new List<string>(), Texts.Wrap("   ", 5));
solution: |
  public static class Texts
  {
      public static List<string> Wrap(string text, int width)
      {
          var lines = new List<string>();
          var line = new StringBuilder();
          foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
          {
              if (line.Length > 0 && line.Length + 1 + word.Length > width)
              {
                  lines.Add(line.ToString());
                  line.Clear();
              }
              if (line.Length > 0)
                  line.Append(' ');
              line.Append(word);
          }
          if (line.Length > 0)
              lines.Add(line.ToString());
          return lines;
      }
  }
explain: |
  Слово переносится, если вместе с пробелом не помещается в текущую строку. Проверка `line.Length > 0` делает две вещи: длинное слово не создаёт пустую строку перед собой, а пробел не ставится в начале. Последняя строка добавляется после цикла — частая забытая деталь.
variants:
  - prompt: |
      Допишите метод `ToSnakeCase`: он переводит имя из `camelCase` или `PascalCase` в `snake_case`. Подчёркивание ставится перед заглавной буквой, если это не первая буква и предыдущий символ — строчная буква или цифра. Последовательность заглавных (аббревиатура) остаётся одним словом: `"HTTPServer"` → `"httpserver"`, `"userID"` → `"user_id"`.
    starter: |
      public static class Names
      {
          public static string ToSnakeCase(string name)
          {
          }
      }
    tests: |
      Assert.Equal("user_id", Names.ToSnakeCase("userId"));
      Assert.Equal("order_line", Names.ToSnakeCase("OrderLine"));
      Assert.Equal("user_id", Names.ToSnakeCase("userID"));
      Assert.Equal("httpserver", Names.ToSnakeCase("HTTPServer"));
      Assert.Equal("page2_title", Names.ToSnakeCase("page2Title"));
      Assert.Equal("x", Names.ToSnakeCase("X"));
      Assert.Equal("", Names.ToSnakeCase(""));
    solution: |
      public static class Names
      {
          public static string ToSnakeCase(string name)
          {
              var sb = new StringBuilder(name.Length + 4);
              for (int i = 0; i < name.Length; i++)
              {
                  char c = name[i];
                  if (char.IsUpper(c) && i > 0 && (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1])))
                      sb.Append('_');
                  sb.Append(char.ToLowerInvariant(c));
              }
              return sb.ToString();
          }
      }
    explain: |
      Граница слова — переход от строчной буквы или цифры к заглавной. Поэтому подряд идущие заглавные не разделяются, а первая буква никогда не получает подчёркивание. `ToLowerInvariant` не зависит от культуры.
```

::::

::::traps

- **`c + 1` с `char`** даёт число, а не символ; цифра — это `c - '0'`.
- **`+=` в цикле** — O(n²); используйте `StringBuilder`.
- **`Split` без `RemoveEmptyEntries`** даёт пустые элементы на двойных пробелах.
- **Многозначные числа** при разборе: `k = k * 10 + d`.
- **Последний токен или строка** остаются в буфере после цикла — добавьте их.
- **`ToLower()` зависит от культуры**; для ключей — `ToLowerInvariant` или `OrdinalIgnoreCase`.
- **Строковое сравнение чисел**: `"10" < "9"`.

::::

::::summary

```quiz
id: strings-recall
type: recall
prompt: Какие приёмы нужны в задачах на строки?
answer: |
  **По символам:** строка неизменяема, один проход по индексу; `c - '0'` — цифра, `c - 'a'` — индекс буквы; `char.IsDigit` понимает Юникод; число вручную `v = v * 10 + d` с проверкой переполнения; собирать результат в `StringBuilder` (`+=` в цикле — O(n²)); счётчик — массив на 26 для латиницы или словарь.
  **Разбор:** вложенность — стек (или рекурсия), например `k[...]`: на `[` сохранить строку и число, на `]` снять и повторить; явное состояние (`inQuotes`, внутри слова) вместо цепочек `Split`/`Replace`; два указателя по `char[]`.
  **Слова:** `Split` с `RemoveEmptyEntries | TrimEntries`; регистр — `OrdinalIgnoreCase`/`ToLowerInvariant`; переносы и стили имён — проход с проверкой границы; числовые части сравнивать как числа.
  **Middle:** `ReadOnlySpan<char>` для разбора без копий.
```

::::

::::test

```quiz
id: test-immutable
type: choice
part: "Разбор строки по символам"
prompt: "Что произойдёт при попытке написать s[0] = 'X' для строки s?"
options:
  - "Ошибка компиляции: индексатор строки только для чтения"
  - "Первый символ заменится"
  - "Исключение во время выполнения"
  - "Создастся новая строка"
answer: 0
explain: |
  Чтобы менять символы, строку превращают в `char[]` (`ToCharArray`), а потом собирают обратно.
```

```quiz
id: test-char-plus
type: output
part: "Разбор строки по символам"
prompt: Что выведет код?
code: |
  char c = 'a';
  c++;
  Console.WriteLine(c);
answer: "b"
explain: |
  `c++` изменяет переменную типа `char` и оставляет её `char`, поэтому печатается символ. А `c + 1` дало бы `int`.
```

```quiz
id: test-isdigit
type: choice
part: "Разбор строки по символам"
prompt: "Почему в разборе числа из ASCII-строки проверяют c >= '0' && c <= '9', а не char.IsDigit(c)?"
options:
  - "char.IsDigit пропускает цифры других письменностей, для которых c - '0' не даёт значение цифры"
  - "char.IsDigit не существует"
  - "char.IsDigit работает только с буквами"
  - "Это одно и то же, разницы нет"
answer: 0
explain: |
  Для «настоящего» разбора пользовательского ввода используют `int.TryParse`, но в ручном разборе диапазон честнее.
```

```quiz
id: test-sb-cost
type: choice
part: "Разбор строки по символам"
prompt: "Какая сложность у сборки строки длины n через += по одному символу?"
options:
  - "O(n²): на каждом шаге копируется вся накопленная строка"
  - "O(n)"
  - "O(log n)"
  - "O(1)"
answer: 0
explain: |
  1 + 2 + … + n символов копирования. `StringBuilder` даёт O(n) в сумме.
```

```quiz
id: test-count-26
type: choice
part: "Разбор строки по символам"
prompt: "Строка состоит только из строчных латинских букв. Сколько памяти займёт подсчёт частот массивом int[26]?"
options:
  - "O(1): размер массива не зависит от длины строки"
  - "O(n)"
  - "O(n²)"
  - "O(log n)"
answer: 0
explain: |
  Размер алфавита — константа. Для произвольных символов понадобился бы словарь.
```

```quiz
id: test-stack-why
type: choice
part: "Стек и состояние при разборе"
prompt: "Почему подсчёта открывающих и закрывающих скобок недостаточно для проверки ([)]?"
options:
  - "Количество совпадает, но закрывающая ) относится не к последней открытой [; это проверяет только стек"
  - "Подсчёт работает, строка правильная"
  - "Скобки нельзя считать"
  - "Нужна сортировка"
answer: 0
explain: |
  Стек хранит порядок открытых скобок, счётчик — только их количество.
```

```quiz
id: test-decode-len
type: input
part: "Стек и состояние при разборе"
prompt: "Метод Decode разворачивает k[...] (повторить текст k раз). Что вернёт Decode(\"2[ab]c\")?"
answer: "ababc"
explain: |
  `ab` повторяется дважды, затем `c` вне скобок.
```

```quiz
id: test-csv-state
type: choice
part: "Стек и состояние при разборе"
prompt: "Как разобрать строку CSV, где поле в кавычках может содержать запятые?"
options:
  - "Пройти по символам с флагом inQuotes: запятая разделяет поля только вне кавычек"
  - "line.Split(',')"
  - "Заменить все кавычки на пустую строку, потом Split"
  - "Регулярным выражением \\w+"
answer: 0
explain: |
  Явное состояние разбора делает поведение на краевых случаях предсказуемым.
```

```quiz
id: test-last-token
type: choice
part: "Стек и состояние при разборе"
prompt: "Разбор по символам накапливает слово в StringBuilder и добавляет его в список, когда встречает пробел. Какая ошибка типична?"
options:
  - "Последнее слово не добавляется: после цикла буфер нужно проверить и сбросить в список"
  - "Первое слово теряется"
  - "StringBuilder нельзя очищать"
  - "Пробелы попадают в слова"
answer: 0
explain: |
  После строки нет пробела, поэтому условие добавления для последнего слова не срабатывает.
```

```quiz
id: test-split-count
type: output
part: "Слова и форматирование"
prompt: Что выведет код?
code: |
  Console.WriteLine("x  y".Split(' ').Length);
answer: "3"
explain: |
  Между двумя пробелами — пустая строка: `"x"`, `""`, `"y"`.
```

```quiz
id: test-culture
type: choice
part: "Слова и форматирование"
prompt: "Чем опасен key.ToLower() для приведения ключей словаря?"
options:
  - "Результат зависит от культуры: в турецкой I превращается в ı без точки, и ключи перестают совпадать"
  - "ToLower() удаляет цифры"
  - "ToLower() меняет исходную строку"
  - "Ничем"
answer: 0
explain: |
  Для ключей — `ToLowerInvariant()` или словарь с `StringComparer.OrdinalIgnoreCase`.
```

```quiz
id: test-version-sort
type: choice
part: "Слова и форматирование"
prompt: "Почему список файлов file2, file10 при обычной сортировке строк выходит в порядке file10, file2?"
options:
  - "Строки сравниваются посимвольно: '1' < '2', и длина числа не учитывается"
  - "Сортировка в C# работает неправильно"
  - "Из-за культуры"
  - "Потому что 10 > 2"
answer: 0
explain: |
  Для «естественного» порядка числовые части выделяют и сравнивают как числа.
```

```quiz
id: test-wrap-long
type: choice
part: "Слова и форматирование"
prompt: "В задаче переноса по ширине 5 встретилось слово elephant (8 букв). Что разумно сделать?"
options:
  - "Уточнить у интервьюера: обычно слово ставят на отдельную строку целиком или режут по ширине"
  - "Удалить слово"
  - "Бросить исключение без обсуждения"
  - "Зациклиться"
answer: 0
explain: |
  Краевой случай меняет поведение — его нужно обсудить, а не угадывать.
```

```quiz
id: test-span
type: choice
part: "Слова и форматирование"
level: middle
prompt: "Что делает line.AsSpan()[..5]?"
options:
  - "Возвращает ReadOnlySpan<char> на первые 5 символов строки без копирования"
  - "Создаёт новую строку из 5 символов"
  - "Обрезает исходную строку"
  - "Возвращает массив char[5]"
answer: 0
explain: |
  Span — окно в существующую память. Строку создают только если она действительно нужна (`ToString()`).
```

```quiz
id: test-parse-span
type: choice
part: "Слова и форматирование"
level: middle
prompt: "Как разобрать число из части строки без создания подстроки?"
options:
  - "int.Parse(span[..comma]) — у int.Parse есть перегрузка для ReadOnlySpan<char>"
  - "int.Parse(line.Substring(0, comma)) — это и есть без подстроки"
  - "Convert.ToInt32(line)"
  - "Никак"
answer: 0
explain: |
  Перегрузки для span есть у `int.Parse`, `int.TryParse`, `double.Parse` и многих других методов разбора.
```

::::
