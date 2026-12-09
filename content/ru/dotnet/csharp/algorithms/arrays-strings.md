---
id: csharp.algorithms.arrays-strings
title: Массивы и строки в задачах
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 2
requires: [csharp.algorithms.complexity, csharp.basics.strings, csharp.basics.arrays]
quickCheck: [swap-reverse, char-count, sb-loop, anagram-way]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-reverse
type: output
prompt: Что выведет код?
code: |
  var a = new[] { 1, 2, 3, 4, 5 };
  for (int i = 0, j = a.Length - 1; i < j; i++, j--)
      (a[i], a[j]) = (a[j], a[i]);
  Console.WriteLine(string.Join(",", a));
answer: "5,4,3,2,1"
explain: |
  Индексы идут навстречу друг другу и меняют элементы местами: 1↔5, 2↔4. Средний элемент остаётся на месте. Массив развёрнут без копии.
variants:
  - code: |
      var a = new[] { 1, 2, 3, 4 };
      for (int i = 0, j = a.Length - 1; i < j; i++, j--)
          (a[i], a[j]) = (a[j], a[i]);
      Console.WriteLine(string.Join(",", a));
    answer: "4,3,2,1"
    explain: |
      Обмены 1↔4 и 2↔3. При чётной длине индексы встречаются между элементами, и цикл заканчивается.
```

::::

::::part Работа с массивом на месте

### Зачем «на месте»

Типичная задача: «разверните массив», «сдвиньте нули в конец», «удалите дубликаты из отсортированного массива». Проще всего создать новый массив и сложить туда результат. Но часто просят сделать это **на месте** (in-place) — без второго массива, за O(1) дополнительной памяти. На собеседовании это проверяет, умеете ли вы управлять индексами.

### Обмен элементов

Основная операция — поменять два элемента местами. В C# это удобно делать через кортеж:

```csharp
(a[i], a[j]) = (a[j], a[i]);
```

Справа сначала собирается пара значений, потом она раскладывается по местам. Временная переменная не нужна.

### Разворот

Два индекса: `i` с начала, `j` с конца. Меняем `a[i]` и `a[j]`, сдвигаем индексы навстречу, пока они не встретятся. Каждый элемент трогаем один раз — O(n) по времени, O(1) по памяти. Для разворота части массива то же самое, только `i` и `j` стоят на границах части. Готовые методы — `Array.Reverse(a)` и `Array.Reverse(a, start, length)`.

### Индекс записи

Второй частый приём — отдельный индекс, **куда писать**. Задача: убрать из массива все нули, сдвинув остальные элементы влево с сохранением порядка.

```csharp
int write = 0;                 // сюда кладём следующий ненулевой
for (int read = 0; read < a.Length; read++)
{
    if (a[read] != 0)
        a[write++] = a[read];  // переносим и сдвигаем место записи
}
// a[0..write) — ненулевые элементы по порядку
for (int k = write; k < a.Length; k++)
    a[k] = 0;                  // хвост заполняем нулями
```

Шаг за шагом:

1. `read` проходит по всем элементам.
2. Ненулевой элемент копируется в позицию `write`, и `write` сдвигается.
3. `write` никогда не обгоняет `read`, поэтому мы не затираем то, что ещё не прочитали.
4. В конце первые `write` элементов — результат, остальное можно обнулить.

Так же решаются «удалить все вхождения значения», «удалить дубликаты из отсортированного массива» (пишем, только если элемент отличается от последнего записанного).

### Границы — главный источник ошибок

- Последний индекс — `a.Length - 1`, не `a.Length`.
- Пустой массив и массив из одного элемента — проверьте, что код их выдерживает.
- В цикле с `a[i + 1]` условие должно быть `i < a.Length - 1`, иначе выход за границу.

```quiz
id: swap-reverse
type: output
prompt: Что выведет код?
code: |
  var a = new[] { 0, 1, 0, 3, 12 };
  int write = 0;
  for (int read = 0; read < a.Length; read++)
      if (a[read] != 0)
          a[write++] = a[read];
  for (int k = write; k < a.Length; k++)
      a[k] = 0;
  Console.WriteLine(string.Join(",", a));
answer: "1,3,12,0,0"
explain: |
  Ненулевые элементы переносятся влево в исходном порядке, `write` в итоге равен 3. Хвост с индекса 3 заполняется нулями.
variants:
  - code: |
      var a = new[] { 1, 1, 2, 3, 3 };
      int write = 1;
      for (int read = 1; read < a.Length; read++)
          if (a[read] != a[write - 1])
              a[write++] = a[read];
      Console.WriteLine(write + ":" + string.Join(",", a.Take(write)));
    answer: "3:1,2,3"
    explain: |
      Элемент записывается, только если отличается от последнего записанного. В отсортированном массиве это удаляет повторы: уникальных три — 1, 2, 3.
```

```quiz
id: bounds-bug
type: find-bug
prompt: Метод должен проверить, отсортирован ли массив по возрастанию, но падает с IndexOutOfRangeException. В какой строке ошибка?
code: |
  static bool IsSorted(int[] a)
  {
      for (int i = 0; i < a.Length; i++)
          if (a[i] > a[i + 1])
              return false;
      return true;
  }
answer: [3, 4]
explain: |
  На последнем шаге `i = a.Length - 1`, и `a[i + 1]` выходит за массив (строка 4). Исправлять условие цикла в строке 3: `i < a.Length - 1`.
variants:
  - code: |
      static int MaxDiff(int[] a)
      {
          int best = 0;
          for (int i = 1; i <= a.Length; i++)
              best = Math.Max(best, a[i] - a[i - 1]);
          return best;
      }
    prompt: Метод должен найти наибольшую разницу между соседними элементами, но падает с IndexOutOfRangeException. В какой строке ошибка?
    answer: [4, 5]
    explain: |
      При `i = a.Length` обращение `a[i]` в строке 5 выходит за массив. Исправлять условие в строке 4: `i < a.Length`.
```

::::

::::part Строки в задачах

### Строка — массив символов, который нельзя менять

`string` в C# неизменяем. `s[i]` читать можно, а `s[i] = 'x'` — ошибка компиляции. Поэтому для задач со строками два пути:

- **собрать новую строку** через `StringBuilder`;
- **превратить в массив** `char[] chars = s.ToCharArray()`, поменять его на месте и собрать обратно `new string(chars)`.

Помните из темы о сложности: `s += c` в цикле копирует строку каждый раз — O(n²). `StringBuilder` — O(n).

### Полезные методы `char`

- `char.IsLetter(c)`, `char.IsDigit(c)`, `char.IsLetterOrDigit(c)`, `char.IsWhiteSpace(c)` — проверки;
- `char.ToLowerInvariant(c)` — привести к нижнему регистру без учёта культуры;
- `c - 'a'` — номер латинской буквы от 0 до 25, `c - '0'` — цифра как число.

### Палиндром

Палиндром читается одинаково с обеих сторон: «шалаш», «А роза упала на лапу Азора» (если не считать пробелы и регистр). Решение — те же два индекса навстречу:

```csharp
static bool IsPalindrome(string s)
{
    int i = 0, j = s.Length - 1;
    while (i < j)
    {
        if (s[i] != s[j])
            return false;  // нашли несовпадение
        i++;
        j--;
    }
    return true;           // все пары совпали
}
```

O(n) по времени и O(1) по памяти. Вариант через `new string(s.Reverse().ToArray()) == s` короче, но создаёт копию.

### Подсчёт символов

Многие задачи сводятся к вопросу «сколько раз встречается каждый символ»: анаграммы, первый неповторяющийся символ, можно ли составить слово из букв.

Если алфавит маленький и известен (например, латинские строчные), хватает массива на 26 счётчиков:

```csharp
var count = new int[26];
foreach (var c in s)
    count[c - 'a']++;  // 'a' → 0, 'b' → 1, …
```

Для произвольных символов — `Dictionary<char, int>`. Массив быстрее и проще, словарь универсальнее.

### Анаграммы

Слова — анаграммы, если состоят из одних и тех же букв: «listen» и «silent». Два способа:

1. **Отсортировать** символы обеих строк и сравнить — O(n log n).
2. **Посчитать** символы: прибавлять для первой строки, вычитать для второй, в конце все счётчики должны быть нулями — O(n).

### Разбиение на слова

`s.Split(' ', StringSplitOptions.RemoveEmptyEntries)` делит строку по пробелам и выбрасывает пустые куски (они появляются из-за двойных пробелов). `string.Join(" ", words)` собирает обратно.

```quiz
id: char-count
type: output
prompt: Что выведет код?
code: |
  var count = new int[26];
  foreach (var c in "banana")
      count[c - 'a']++;
  Console.WriteLine($"{count[0]} {count[1]} {count['n' - 'a']}");
answer: "3 1 2"
explain: |
  `count[0]` — буква a (3 раза), `count[1]` — b (1 раз), `'n' - 'a'` — индекс буквы n (2 раза).
variants:
  - code: |
      var count = new Dictionary<char, int>();
      foreach (var c in "hello")
          count[c] = count.GetValueOrDefault(c) + 1;
      Console.WriteLine($"{count['l']} {count.Count}");
    answer: "2 4"
    explain: |
      Буква l встречается дважды. Различных букв четыре: h, e, l, o.
```

```quiz
id: sb-loop
type: choice
prompt: Почему для сборки строки из 100 000 частей в цикле используют StringBuilder, а не s += part?
options:
  - "string неизменяем, и каждый += копирует всю накопленную строку — O(n²); StringBuilder дописывает в буфер — O(n)"
  - "+= не работает со строками длиннее 65 535 символов"
  - "StringBuilder автоматически распараллеливает работу"
  - "+= меняет исходную строку, и это небезопасно"
answer: 0
explain: |
  Каждая конкатенация создаёт новую строку и копирует в неё старую. `StringBuilder` хранит изменяемый буфер, который растёт вдвое, как `List<T>`.
variants:
  - prompt: "Почему код `s[0] = 'X';` для строки s не компилируется?"
    options:
      - "string неизменяем: индексатор только читает символ"
      - "Индексы строк начинаются с 1"
      - "Символ нужно писать в двойных кавычках"
      - "Строки нельзя индексировать"
    answer: 0
    explain: |
      Чтобы изменить символ, строку превращают в `char[]` (`ToCharArray()`), меняют массив и собирают `new string(chars)`.
```

```quiz
id: anagram-way
type: choice
prompt: Как проверить, что две строки из строчных латинских букв — анаграммы, за O(n)?
options:
  - "Посчитать буквы массивом из 26 счётчиков: +1 для первой строки, −1 для второй, в конце все нули"
  - "Отсортировать обе строки и сравнить"
  - "Для каждой буквы первой строки вызвать Contains у второй"
  - "Сравнить длины строк"
answer: 0
explain: |
  Подсчёт — один проход по каждой строке. Сортировка тоже верна, но это O(n log n). Contains в цикле даёт O(n²) и не учитывает количество повторов.
variants:
  - prompt: Как найти первый неповторяющийся символ строки за O(n)?
    options:
      - "Первым проходом посчитать символы в словаре, вторым — найти первый символ со счётчиком 1"
      - "Для каждого символа вызвать IndexOf и LastIndexOf"
      - "Отсортировать строку и взять первый символ"
      - "Взять первый символ строки"
    answer: 0
    explain: |
      Два прохода — O(n). `IndexOf` и `LastIndexOf` для каждого символа — это O(n²), сортировка теряет исходный порядок.
```

:::level middle

### Unicode и `char`

`char` в .NET — это 16-битная единица UTF-16, а не всегда целый символ. Эмодзи и редкие иероглифы занимают **два** `char` (суррогатную пару). Поэтому разворот строки через `char[]` ломает эмодзи, а `s.Length` считает единицы UTF-16, а не видимые символы. Для таких текстов используют `StringInfo` и `Rune` (`s.EnumerateRunes()`). На собеседовании достаточно упомянуть, что разворот по `char` корректен для ASCII и обычной кириллицы.

### Span вместо подстрок

`s.Substring(...)` создаёт новую строку. В горячем коде вместо неё берут `s.AsSpan(start, length)` — окно в ту же память без копирования. `ReadOnlySpan<char>` умеет сравнение, поиск, `Trim`, разбор чисел (`int.Parse(span)`).

```quiz
id: surrogate
type: choice
level: middle
prompt: Почему разворот строки через char[] может испортить эмодзи?
options:
  - "Эмодзи занимает два char (суррогатную пару), и разворот меняет их порядок"
  - "char не умеет хранить эмодзи совсем"
  - "Array.Reverse пропускает эмодзи"
  - "Эмодзи хранятся отдельно от строки"
answer: 0
explain: |
  UTF-16 кодирует символы вне базовой плоскости двумя `char`. После разворота пара идёт в обратном порядке и перестаёт быть корректным символом.
```

:::

::::

::::practice

```quiz
id: palindrome-task
type: code
lang: csharp
prompt: |
  Допишите метод `IsPalindrome`: строка — палиндром, если после удаления всего, кроме букв и цифр, и без учёта регистра она читается одинаково в обе стороны. Используйте два индекса навстречу, без создания новой строки.
starter: |
  public static class Texts
  {
      public static bool IsPalindrome(string s)
      {
      }
  }
tests: |
  Assert.True(Texts.IsPalindrome("А роза упала на лапу Азора"));
  Assert.True(Texts.IsPalindrome("Was it a car or a cat I saw?"));
  Assert.False(Texts.IsPalindrome("hello"));
  Assert.True(Texts.IsPalindrome(""));
  Assert.True(Texts.IsPalindrome(".,!"));
  Assert.False(Texts.IsPalindrome("ab"));
solution: |
  public static class Texts
  {
      public static bool IsPalindrome(string s)
      {
          int i = 0, j = s.Length - 1;
          while (i < j)
          {
              if (!char.IsLetterOrDigit(s[i])) { i++; continue; }
              if (!char.IsLetterOrDigit(s[j])) { j--; continue; }
              if (char.ToLowerInvariant(s[i]) != char.ToLowerInvariant(s[j]))
                  return false;
              i++;
              j--;
          }
          return true;
      }
  }
explain: |
  Индексы пропускают знаки и пробелы, а буквы сравниваются в нижнем регистре. Строка не копируется: O(n) по времени и O(1) по памяти.
variants:
  - prompt: |
      Допишите метод `ReverseWords`: он возвращает слова строки в обратном порядке, разделённые одним пробелом. Лишние пробелы в начале, в конце и между словами убираются.
    starter: |
      public static class Texts
      {
          public static string ReverseWords(string s)
          {
          }
      }
    tests: |
      Assert.Equal("blue is sky the", Texts.ReverseWords("the sky is blue"));
      Assert.Equal("world hello", Texts.ReverseWords("  hello   world  "));
      Assert.Equal("one", Texts.ReverseWords("one"));
      Assert.Equal("", Texts.ReverseWords("   "));
    solution: |
      public static class Texts
      {
          public static string ReverseWords(string s)
          {
              var words = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
              Array.Reverse(words);
              return string.Join(" ", words);
          }
      }
    explain: |
      `RemoveEmptyEntries` выбрасывает пустые куски от двойных пробелов. `Array.Reverse` разворачивает массив слов на месте, `string.Join` собирает строку с одним пробелом.
```

```quiz
id: compress-task
type: code
lang: csharp
prompt: |
  Допишите метод `Compress`: он сжимает подряд идущие одинаковые символы в пару «символ + количество»: `"aaabccc"` → `"a3b1c3"`. Если сжатая строка не короче исходной, верните исходную. Собирайте результат через `StringBuilder`.
starter: |
  public static class Texts
  {
      public static string Compress(string s)
      {
      }
  }
tests: |
  Assert.Equal("a3b1c3", Texts.Compress("aaabccc"));
  Assert.Equal("abc", Texts.Compress("abc"));
  Assert.Equal("x10", Texts.Compress("xxxxxxxxxx"));
  Assert.Equal("", Texts.Compress(""));
  Assert.Equal("aabb", Texts.Compress("aabb"));
solution: |
  public static class Texts
  {
      public static string Compress(string s)
      {
          var sb = new StringBuilder();
          int i = 0;
          while (i < s.Length)
          {
              int j = i;
              while (j < s.Length && s[j] == s[i])
                  j++;
              sb.Append(s[i]).Append(j - i);
              i = j;
          }
          return sb.Length < s.Length ? sb.ToString() : s;
      }
  }
explain: |
  Индекс `j` бежит до конца серии одинаковых символов, длина серии — `j - i`. Затем `i` перескакивает на начало следующей серии. Каждый символ просматривается один раз — O(n).
variants:
  - prompt: |
      Допишите метод `MoveZeroes`: он переносит все нули массива в конец **на месте**, сохраняя порядок остальных элементов. Новый массив не создавайте.
    starter: |
      public static class Arrays
      {
          public static void MoveZeroes(int[] a)
          {
          }
      }
    tests: |
      var a = new[] { 0, 1, 0, 3, 12 };
      Arrays.MoveZeroes(a);
      Assert.Equal(new[] { 1, 3, 12, 0, 0 }, a);
      var b = new[] { 0, 0 };
      Arrays.MoveZeroes(b);
      Assert.Equal(new[] { 0, 0 }, b);
      var c = new[] { 4, 5 };
      Arrays.MoveZeroes(c);
      Assert.Equal(new[] { 4, 5 }, c);
    solution: |
      public static class Arrays
      {
          public static void MoveZeroes(int[] a)
          {
              int write = 0;
              for (int read = 0; read < a.Length; read++)
              {
                  if (a[read] != 0)
                      a[write++] = a[read];
              }
              for (int k = write; k < a.Length; k++)
                  a[k] = 0;
          }
      }
    explain: |
      Индекс записи `write` собирает ненулевые элементы в начале массива, потом хвост заполняется нулями. O(n) по времени, O(1) по памяти.
```

::::

::::traps

- **`string` неизменяем:** `s[i] = c` не компилируется. Меняйте `char[]` или собирайте `StringBuilder`.
- **`s += …` в цикле — O(n²).**
- **Границы:** последний индекс — `Length - 1`; с `a[i + 1]` цикл идёт до `Length - 1`.
- **Пустая строка и массив из одного элемента** — проверяйте отдельно.
- **Два индекса навстречу** — разворот и палиндром за O(1) памяти.
- **Индекс записи** — удаление и сдвиг элементов на месте с сохранением порядка.
- **Подсчёт символов:** массив на 26 для латиницы, `Dictionary<char, int>` в общем случае.
- **`Split` без `RemoveEmptyEntries`** даёт пустые строки на двойных пробелах.

::::

::::summary

```quiz
id: arrays-strings-recall
type: recall
prompt: Какие приёмы используют в задачах на массивы и строки?
answer: |
  **На месте:** обмен `(a[i], a[j]) = (a[j], a[i])`; два индекса навстречу — разворот, палиндром; индекс записи `write` и индекс чтения `read` — удалить элементы, сдвинуть нули, убрать дубликаты из отсортированного массива с сохранением порядка. O(1) памяти.
  **Строки:** неизменяемы — `ToCharArray()` + `new string(...)` или `StringBuilder` (не `+=` в цикле). `char.IsLetterOrDigit`, `ToLowerInvariant`, `c - 'a'`.
  **Подсчёт:** `int[26]` для латиницы, `Dictionary<char, int>` в общем случае. Анаграммы — подсчёт за O(n) или сортировка за O(n log n); первый уникальный символ — два прохода.
  **Слова:** `Split(' ', RemoveEmptyEntries)`, `string.Join`.
  **Границы:** `Length - 1`, пустые входы, один элемент.
  **Middle:** `char` — единица UTF-16, эмодзи занимают два `char`; `AsSpan` вместо `Substring` без копий.
```

::::

::::test

```quiz
id: test-inplace
type: choice
part: "Работа с массивом на месте"
prompt: Что значит решить задачу с массивом «на месте» (in-place)?
options:
  - "Изменить исходный массив, используя O(1) дополнительной памяти"
  - "Решить задачу без циклов"
  - "Вернуть новый массив того же размера"
  - "Не менять массив вообще"
answer: 0
explain: |
  Никаких копий и вспомогательных коллекций размера n — только несколько переменных-индексов.
```

```quiz
id: test-swap
type: output
part: "Работа с массивом на месте"
prompt: Что выведет код?
code: |
  var a = new[] { 10, 20, 30 };
  (a[0], a[2]) = (a[2], a[0]);
  Console.WriteLine(string.Join(",", a));
answer: "30,20,10"
explain: |
  Кортеж справа сначала читает оба значения, потом присваивает их крест-накрест. Временная переменная не нужна.
```

```quiz
id: test-write-index
type: output
part: "Работа с массивом на месте"
prompt: Что выведет код?
code: |
  var a = new[] { 3, 2, 2, 3, 4 };
  int write = 0;
  foreach (var x in a)
      if (x != 3)
          a[write++] = x;
  Console.WriteLine(write + ":" + string.Join(",", a.Take(write)));
answer: "3:2,2,4"
explain: |
  Все элементы, кроме 3, переносятся в начало по порядку. `write` — количество оставшихся.
variants:
  - code: |
      var a = new[] { 5, 0, 5, 1 };
      int write = 0;
      foreach (var x in a)
          if (x != 5)
              a[write++] = x;
      Console.WriteLine(write + ":" + string.Join(",", a.Take(write)));
    answer: "2:0,1"
    explain: |
      Пятёрки пропускаются, 0 и 1 переносятся в начало массива.
```

```quiz
id: test-reverse-cost
type: choice
part: "Работа с массивом на месте"
prompt: Какая сложность у разворота массива двумя индексами навстречу?
options:
  - "O(n) по времени, O(1) по памяти"
  - "O(n²) по времени, O(1) по памяти"
  - "O(n) по времени, O(n) по памяти"
  - "O(log n) по времени"
answer: 0
explain: |
  Примерно n/2 обменов, только две переменные-индекса.
```

```quiz
id: test-bounds
type: find-bug
part: "Работа с массивом на месте"
prompt: Метод должен вернуть последний элемент массива, но бросает исключение. В какой строке ошибка?
code: |
  static int Last(int[] a)
  {
      return a[a.Length];
  }
answer: 3
explain: |
  Индексы идут от 0 до `Length - 1`. Нужно `a[a.Length - 1]` или `a[^1]`.
```

```quiz
id: test-immutable
type: choice
part: "Строки в задачах"
prompt: Как изменить второй символ строки s на 'x'?
options:
  - "var c = s.ToCharArray(); c[1] = 'x'; s = new string(c);"
  - "s[1] = 'x';"
  - "s.Chars[1] = 'x';"
  - "s.Replace(1, 'x');"
answer: 0
explain: |
  Строка неизменяема. Меняют массив символов и собирают из него новую строку.
```

```quiz
id: test-palindrome-out
type: output
part: "Строки в задачах"
prompt: Что выведет код?
code: |
  static bool P(string s)
  {
      for (int i = 0, j = s.Length - 1; i < j; i++, j--)
          if (s[i] != s[j]) return false;
      return true;
  }
  Console.WriteLine($"{P("level")} {P("Level")}");
answer: "True False"
explain: |
  «level» читается одинаково в обе стороны. В «Level» сравниваются 'L' и 'l' — это разные символы, регистр не приведён.
```

```quiz
id: test-count-array
type: choice
part: "Строки в задачах"
prompt: "Что делает выражение `count[c - 'a']++` для строчной латинской буквы c?"
options:
  - "Увеличивает счётчик этой буквы: 'a' → индекс 0, 'z' → 25"
  - "Сдвигает символ на одну букву вперёд"
  - "Удаляет букву из строки"
  - "Не компилируется: char нельзя вычитать"
answer: 0
explain: |
  `char` — числовой код. Разность с `'a'` даёт номер буквы в алфавите, который служит индексом счётчика.
```

```quiz
id: test-split
type: output
part: "Строки в задачах"
prompt: Что выведет код?
code: |
  var parts = "a  b".Split(' ');
  var clean = "a  b".Split(' ', StringSplitOptions.RemoveEmptyEntries);
  Console.WriteLine($"{parts.Length} {clean.Length}");
answer: "3 2"
explain: |
  Между двумя пробелами получается пустая строка: ["a", "", "b"]. `RemoveEmptyEntries` её выбрасывает.
```

```quiz
id: test-anagram
type: multi
part: "Строки в задачах"
prompt: Какие способы верно проверяют, что две строки — анаграммы?
options:
  - "Отсортировать символы обеих строк и сравнить результаты"
  - "Посчитать символы: +1 для первой строки, −1 для второй, проверить, что все счётчики нули"
  - "Проверить, что каждый символ первой строки есть во второй через Contains"
  - "Сравнить длины строк"
answer: [0, 1]
explain: |
  `Contains` не учитывает количество повторов: «aab» и «abb» прошли бы проверку. Одинаковая длина — необходимое, но не достаточное условие.
```

```quiz
id: test-first-unique
type: output
part: "Строки в задачах"
prompt: Что выведет код?
code: |
  var s = "swiss";
  var count = new Dictionary<char, int>();
  foreach (var c in s)
      count[c] = count.GetValueOrDefault(c) + 1;
  Console.WriteLine(s.First(c => count[c] == 1));
answer: "w"
explain: |
  s встречается 3 раза, w и i — по разу. Второй проход по строке находит первый символ со счётчиком 1 — w.
```

```quiz
id: test-utf16
type: choice
part: "Строки в задачах"
level: middle
prompt: "Чему равно \"😀\".Length в C#?"
options:
  - "2"
  - "1"
  - "4"
  - "0"
answer: 0
explain: |
  Эмодзи кодируется суррогатной парой из двух `char` UTF-16. `Length` считает `char`, а не видимые символы.
```

```quiz
id: test-span
type: choice
part: "Строки в задачах"
level: middle
prompt: Чем s.AsSpan(2, 3) отличается от s.Substring(2, 3)?
options:
  - "AsSpan даёт окно в ту же память без копирования, Substring создаёт новую строку"
  - "AsSpan изменяет исходную строку"
  - "Substring работает быстрее, потому что не выделяет память"
  - "Ничем, это синонимы"
answer: 0
explain: |
  `ReadOnlySpan<char>` указывает на часть существующей строки. Это убирает выделения памяти в часто вызываемом коде.
```

::::
