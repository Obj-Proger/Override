---
id: csharp.algorithms.two-pointers
title: Два указателя и скользящее окно
level: junior
tracks: [backend, fullstack]
minutes: 35
order: 4
requires: [csharp.algorithms.hashing]
quickCheck: [sorted-pair, window-sum, window-shrink, when-pointers]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-meet
type: output
prompt: Сколько шагов сделает цикл? Что выведет код?
code: |
  int left = 0, right = 9, steps = 0;
  while (left < right)
  {
      left++;
      right--;
      steps++;
  }
  Console.WriteLine(steps);
answer: "5"
explain: |
  Указатели сближаются на 2 за шаг, расстояние 9 исчезает за 5 шагов. Каждый элемент проходится один раз — O(n).
variants:
  - code: |
      int left = 0, right = 6, steps = 0;
      while (left < right)
      {
          left++;
          right--;
          steps++;
      }
      Console.WriteLine(steps);
    answer: "3"
    explain: |
      После трёх шагов `left = right = 3`, и цикл останавливается.
```

::::

::::part Два указателя в отсортированном массиве

### Когда массив уже отсортирован

В теме о хеш-таблицах «две суммы» решалась словарём за O(n) времени и O(n) памяти. Если массив **отсортирован**, можно обойтись без словаря — O(1) памяти. Помогают **два указателя**: индексы, которые движутся по массиву по определённому правилу.

### Две суммы в отсортированном массиве

Ставим `left` на начало, `right` на конец и смотрим на сумму `a[left] + a[right]`:

- сумма **равна** `target` — ответ найден;
- сумма **меньше** — нужно больше, сдвигаем `left` вправо (там числа крупнее);
- сумма **больше** — нужно меньше, сдвигаем `right` влево.

```csharp
static (int, int) PairWithSum(int[] sorted, int target)
{
    int left = 0, right = sorted.Length - 1;
    while (left < right)
    {
        int sum = sorted[left] + sorted[right];
        if (sum == target)
            return (left, right);
        if (sum < target)
            left++;   // нужна сумма больше
        else
            right--;  // нужна сумма меньше
    }
    return (-1, -1);
}
```

Для `[1, 3, 4, 6, 9]` и `target = 10`:

1. 1 + 9 = 10 — сразу ответ `(0, 4)`.

Для `target = 7`:

1. 1 + 9 = 10 > 7 → `right` на 6.
2. 1 + 6 = 7 — ответ `(0, 3)`.

### Почему мы ничего не пропускаем

Когда сумма меньше цели, `a[left]` не подходит **ни к одному** оставшемуся элементу: даже с самым большим (`a[right]`) суммы не хватает. Значит, `a[left]` можно выбросить. Аналогично с `a[right]`, когда сумма больше. На каждом шаге один элемент отбрасывается, поэтому шагов не больше n.

### Указатели в одну сторону

Указатели не обязаны идти навстречу. **Слияние двух отсортированных массивов** — по указателю на каждый массив: берём меньший из текущих элементов и сдвигаем его указатель. Так же ищут пересечение двух отсортированных массивов. O(n + m).

```csharp
static int[] Merge(int[] a, int[] b)
{
    var result = new int[a.Length + b.Length];
    int i = 0, j = 0, k = 0;
    while (i < a.Length && j < b.Length)
        result[k++] = a[i] <= b[j] ? a[i++] : b[j++];
    while (i < a.Length) result[k++] = a[i++];  // остаток a
    while (j < b.Length) result[k++] = b[j++];  // остаток b
    return result;
}
```

Не забывайте «хвосты»: когда один массив кончился, во втором ещё могут остаться элементы.

```quiz
id: sorted-pair
type: output
prompt: Что выведет код?
code: |
  var a = new[] { 2, 3, 5, 8, 11 };
  int left = 0, right = a.Length - 1, target = 13;
  while (left < right)
  {
      int sum = a[left] + a[right];
      if (sum == target) break;
      if (sum < target) left++; else right--;
  }
  Console.WriteLine($"{a[left]} {a[right]}");
answer: "2 11"
explain: |
  Первая же пара 2 + 11 = 13 совпала с целью.
variants:
  - code: |
      var a = new[] { 1, 2, 4, 7, 10 };
      int left = 0, right = a.Length - 1, target = 9;
      while (left < right)
      {
          int sum = a[left] + a[right];
          if (sum == target) break;
          if (sum < target) left++; else right--;
      }
      Console.WriteLine($"{a[left]} {a[right]}");
    answer: "2 7"
    explain: |
      1 + 10 = 11 > 9 → right на 7. 1 + 7 = 8 < 9 → left на 2. 2 + 7 = 9 — найдено.
```

```quiz
id: when-pointers
type: choice
prompt: Почему два указателя навстречу работают для поиска пары с суммой target только в отсортированном массиве?
options:
  - "Решение, какой указатель двигать, опирается на то, что слева числа меньше, а справа больше"
  - "В неотсортированном массиве указатели выйдут за границы"
  - "Сортировка нужна, чтобы убрать дубликаты"
  - "Это не так, порядок не важен"
answer: 0
explain: |
  «Сумма мала — двигаем left, чтобы взять число побольше» верно только при возрастающем порядке. В неотсортированном массиве сдвиг может пропустить пару.
variants:
  - prompt: Массив не отсортирован. Как найти пару с суммой target, если нужно O(n) времени?
    options:
      - "Хеш-таблицей: для каждого элемента проверять, встречалось ли target − a[i]"
      - "Двумя указателями навстречу без сортировки"
      - "Бинарным поиском без сортировки"
      - "Это невозможно быстрее O(n²)"
    answer: 0
    explain: |
      Указатели требуют порядка. Сортировка + указатели — O(n log n), словарь — O(n) времени и O(n) памяти.
```

::::

::::part Скользящее окно

### Задачи про подотрезки

«Найдите максимальную сумму трёх подряд идущих элементов», «самую длинную подстроку без повторяющихся символов», «кратчайший отрезок с суммой не меньше S». Это задачи про **непрерывный отрезок** массива или строки. Наивно — перебрать все отрезки: O(n²) или O(n³). **Скользящее окно** решает их за O(n).

Окно — отрезок `[left, right]`, который двигается по массиву. Вместо пересчёта с нуля мы **обновляем** результат: добавляем элемент, вошедший справа, и убираем вышедший слева.

### Окно фиксированного размера

Максимальная сумма `k` подряд идущих элементов:

```csharp
static int MaxWindowSum(int[] a, int k)
{
    int sum = 0;
    for (int i = 0; i < k; i++)
        sum += a[i];             // первое окно
    int best = sum;
    for (int i = k; i < a.Length; i++)
    {
        sum += a[i] - a[i - k];  // вошёл a[i], вышел a[i − k]
        best = Math.Max(best, sum);
    }
    return best;
}
```

Для `[1, 4, 2, 10, 2, 3]` и `k = 3`: окна дают суммы 7, 16, 14, 15. Каждый сдвиг — одно сложение и одно вычитание, а не k сложений.

### Окно переменного размера

Самая длинная подстрока без повторяющихся символов. Правило:

1. Расширяем окно вправо, добавляя символ `s[right]`.
2. Пока в окне есть повтор — **сужаем** слева, убирая `s[left]`.
3. После этого окно корректно, обновляем лучший ответ.

```csharp
static int LongestUnique(string s)
{
    var inWindow = new HashSet<char>();
    int left = 0, best = 0;
    for (int right = 0; right < s.Length; right++)
    {
        while (inWindow.Contains(s[right]))
            inWindow.Remove(s[left++]);  // сужаем, пока есть повтор
        inWindow.Add(s[right]);
        best = Math.Max(best, right - left + 1);
    }
    return best;
}
```

Для «abcabcbb» окна растут до «abc» (длина 3), затем каждый новый символ выталкивает свой старый экземпляр. Ответ 3.

### Почему это O(n), хотя есть вложенный while

`right` проходит строку один раз. `left` тоже только растёт и не обгоняет `right`. Каждый символ **один раз** входит в окно и **один раз** выходит — всего не больше 2n операций. Вложенный цикл не делает сложность квадратичной, если внутренний указатель не возвращается назад.

### Когда окно не работает

Окно с сужением требует, чтобы при расширении «становилось хуже» монотонно. Например, «сумма не меньше S» с **неотрицательными** числами: добавили элемент — сумма выросла, убрали — уменьшилась. Если в массиве есть отрицательные числа, это свойство ломается, и нужны префиксные суммы со словарём.

```quiz
id: window-sum
type: output
prompt: Что выведет код?
code: |
  var a = new[] { 2, 1, 5, 1, 3, 2 };
  int k = 3, sum = a[0] + a[1] + a[2], best = sum;
  for (int i = k; i < a.Length; i++)
  {
      sum += a[i] - a[i - k];
      best = Math.Max(best, sum);
  }
  Console.WriteLine(best);
answer: "9"
explain: |
  Окна: 2+1+5 = 8, 1+5+1 = 7, 5+1+3 = 9, 1+3+2 = 6. Максимум 9.
variants:
  - code: |
      var a = new[] { 4, 2, 1, 7, 8 };
      int k = 2, sum = a[0] + a[1], best = sum;
      for (int i = k; i < a.Length; i++)
      {
          sum += a[i] - a[i - k];
          best = Math.Max(best, sum);
      }
      Console.WriteLine(best);
    answer: "15"
    explain: |
      Окна по два: 6, 3, 8, 15. Максимум — 7 + 8.
```

```quiz
id: window-shrink
type: output
prompt: Что выведет код?
code: |
  var s = "pwwkew";
  var inWindow = new HashSet<char>();
  int left = 0, best = 0;
  for (int right = 0; right < s.Length; right++)
  {
      while (inWindow.Contains(s[right]))
          inWindow.Remove(s[left++]);
      inWindow.Add(s[right]);
      best = Math.Max(best, right - left + 1);
  }
  Console.WriteLine(best);
answer: "3"
explain: |
  Самая длинная подстрока без повторов — «wke» длины 3. «pwke» не подходит: это не непрерывный отрезок.
variants:
  - code: |
      var s = "bbbb";
      var inWindow = new HashSet<char>();
      int left = 0, best = 0;
      for (int right = 0; right < s.Length; right++)
      {
          while (inWindow.Contains(s[right]))
              inWindow.Remove(s[left++]);
          inWindow.Add(s[right]);
          best = Math.Max(best, right - left + 1);
      }
      Console.WriteLine(best);
    answer: "1"
    explain: |
      Каждая новая «b» выталкивает предыдущую, окно всегда из одного символа.
```

```quiz
id: window-why-linear
type: choice
prompt: Почему скользящее окно с вложенным while работает за O(n), а не O(n²)?
options:
  - "Оба указателя только растут: каждый элемент один раз входит в окно и один раз выходит"
  - "Внутренний while никогда не выполняется"
  - "HashSet ускоряет циклы в n раз"
  - "Это ошибка, сложность O(n²)"
answer: 0
explain: |
  Суммарно `left` сдвигается не больше n раз за всё время работы, а не n раз на каждой итерации внешнего цикла.
```

:::level middle

### Окно со словарём счётчиков

Когда окно должно содержать «не больше k различных символов» или «все символы шаблона», вместо `HashSet` хранят `Dictionary<char, int>` — сколько раз каждый символ лежит в окне. Убирая символ слева, уменьшают счётчик и удаляют ключ, если он стал нулём; `Count` словаря — число различных символов в окне.

### Минимальное окно

«Кратчайший подмассив с суммой ≥ S» — обратная схема: расширяем, пока условие не выполнится, затем сужаем, **пока оно ещё выполняется**, и на каждом сужении обновляем минимум длины. Шаблон тот же, меняется только момент, когда обновляется ответ.

```quiz
id: k-distinct
type: choice
level: middle
prompt: Как в окне отслеживать число различных символов, если символы могут повторяться?
options:
  - "Dictionary<char, int> со счётчиками: при выходе символа уменьшать счётчик и удалять ключ на нуле; Count — число различных"
  - "HashSet<char>: удалять символ при каждом выходе"
  - "Хранить окно как подстроку и вызывать Distinct().Count() на каждом шаге"
  - "Считать длину окна"
answer: 0
explain: |
  `HashSet` удалил бы символ, хотя в окне остался его второй экземпляр. `Distinct` на каждом шаге — это O(k) лишней работы.
```

:::

::::

::::practice

```quiz
id: merge-task
type: code
lang: csharp
prompt: |
  Допишите метод `Merge`: он сливает два отсортированных по возрастанию массива в один отсортированный. `Array.Sort` и LINQ не используйте — нужен проход двумя указателями за O(n + m).
starter: |
  public static class Sorted
  {
      public static int[] Merge(int[] a, int[] b)
      {
      }
  }
tests: |
  Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, Sorted.Merge(new[] { 1, 3, 5 }, new[] { 2, 4, 6 }));
  Assert.Equal(new[] { 1, 2, 2, 3 }, Sorted.Merge(new[] { 2 }, new[] { 1, 2, 3 }));
  Assert.Equal(new[] { 7 }, Sorted.Merge(new int[0], new[] { 7 }));
  Assert.Equal(new int[0], Sorted.Merge(new int[0], new int[0]));
  var big = Sorted.Merge(Enumerable.Range(0, 100_000).Select(x => x * 2).ToArray(),
                         Enumerable.Range(0, 100_000).Select(x => x * 2 + 1).ToArray());
  Assert.Equal(199_999, big[^1]);
  Assert.Equal(12_345, big[12_345]);
solution: |
  public static class Sorted
  {
      public static int[] Merge(int[] a, int[] b)
      {
          var result = new int[a.Length + b.Length];
          int i = 0, j = 0, k = 0;
          while (i < a.Length && j < b.Length)
              result[k++] = a[i] <= b[j] ? a[i++] : b[j++];
          while (i < a.Length)
              result[k++] = a[i++];
          while (j < b.Length)
              result[k++] = b[j++];
          return result;
      }
  }
explain: |
  На каждом шаге берётся меньший из двух текущих элементов. Когда один массив кончился, остаток другого копируется как есть.
variants:
  - prompt: |
      Допишите метод `PairWithSum`: массив отсортирован по возрастанию, найдите индексы `(i, j)`, `i < j`, с суммой `target`. Если пар несколько, подойдёт любая. Если пары нет — `(-1, -1)`. Без словаря: O(1) дополнительной памяти.
    starter: |
      public static class Sorted
      {
          public static (int, int) PairWithSum(int[] a, int target)
          {
          }
      }
    tests: |
      var a = new[] { 1, 3, 4, 6, 9 };
      var (i, j) = Sorted.PairWithSum(a, 7);
      Assert.True(i < j && a[i] + a[j] == 7);
      Assert.Equal((-1, -1), Sorted.PairWithSum(a, 100));
      Assert.Equal((-1, -1), Sorted.PairWithSum(new[] { 5 }, 10));
      var big = Enumerable.Range(0, 100_000).ToArray();
      var (x, y) = Sorted.PairWithSum(big, 150_000);
      Assert.True(x < y && x + y == 150_000);
    solution: |
      public static class Sorted
      {
          public static (int, int) PairWithSum(int[] a, int target)
          {
              int left = 0, right = a.Length - 1;
              while (left < right)
              {
                  int sum = a[left] + a[right];
                  if (sum == target)
                      return (left, right);
                  if (sum < target)
                      left++;
                  else
                      right--;
              }
              return (-1, -1);
          }
      }
    explain: |
      Мала сумма — двигаем левый указатель к большим числам, велика — правый к меньшим. Каждый шаг отбрасывает элемент, который точно не войдёт в ответ.
```

```quiz
id: window-task
type: code
lang: csharp
prompt: |
  Допишите метод `LongestUnique`: он возвращает длину самой длинной подстроки без повторяющихся символов. Решение — скользящее окно за O(n): тест использует строку из 100 000 символов.
starter: |
  public static class Windows
  {
      public static int LongestUnique(string s)
      {
      }
  }
tests: |
  Assert.Equal(3, Windows.LongestUnique("abcabcbb"));
  Assert.Equal(1, Windows.LongestUnique("bbbbb"));
  Assert.Equal(3, Windows.LongestUnique("pwwkew"));
  Assert.Equal(0, Windows.LongestUnique(""));
  Assert.Equal(5, Windows.LongestUnique("abcde"));
  var big = string.Concat(Enumerable.Repeat("abcdefghij", 10_000));
  Assert.Equal(10, Windows.LongestUnique(big));
solution: |
  public static class Windows
  {
      public static int LongestUnique(string s)
      {
          var inWindow = new HashSet<char>();
          int left = 0, best = 0;
          for (int right = 0; right < s.Length; right++)
          {
              while (inWindow.Contains(s[right]))
                  inWindow.Remove(s[left++]);
              inWindow.Add(s[right]);
              best = Math.Max(best, right - left + 1);
          }
          return best;
      }
  }
explain: |
  Окно `[left, right]` всегда без повторов. Новый символ, который уже есть в окне, заставляет сужать окно слева, пока старый экземпляр не выйдет. Каждый символ входит и выходит один раз.
variants:
  - prompt: |
      Допишите метод `ShortestWithSum`: массив из положительных чисел; верните длину самого короткого непрерывного подмассива с суммой не меньше `s`. Если такого нет — 0. Решение — скользящее окно за O(n).
    starter: |
      public static class Windows
      {
          public static int ShortestWithSum(int[] a, int s)
          {
          }
      }
    tests: |
      Assert.Equal(2, Windows.ShortestWithSum(new[] { 2, 3, 1, 2, 4, 3 }, 7));
      Assert.Equal(1, Windows.ShortestWithSum(new[] { 1, 4, 4 }, 4));
      Assert.Equal(0, Windows.ShortestWithSum(new[] { 1, 1, 1 }, 11));
      Assert.Equal(3, Windows.ShortestWithSum(new[] { 1, 2, 3 }, 6));
      var big = Enumerable.Repeat(1, 100_000).ToArray();
      Assert.Equal(50_000, Windows.ShortestWithSum(big, 50_000));
    solution: |
      public static class Windows
      {
          public static int ShortestWithSum(int[] a, int s)
          {
              int left = 0, sum = 0, best = int.MaxValue;
              for (int right = 0; right < a.Length; right++)
              {
                  sum += a[right];
                  while (sum >= s)
                  {
                      best = Math.Min(best, right - left + 1);
                      sum -= a[left++];
                  }
              }
              return best == int.MaxValue ? 0 : best;
          }
      }
    explain: |
      Расширяем окно, пока сумма не достигнет `s`, затем сужаем, пока она остаётся достаточной, и на каждом сужении запоминаем длину. Положительные числа гарантируют, что сужение только уменьшает сумму.
```

::::

::::traps

- **Два указателя навстречу требуют сортировки.** Без неё — хеш-таблица или сначала `Array.Sort` (O(n log n)).
- **При слиянии не забывайте хвосты** — остатки одного из массивов.
- **Окно обновляют, а не пересчитывают:** вошёл справа — добавили, вышел слева — убрали.
- **Вложенный `while` в окне — всё ещё O(n)**, если `left` только растёт.
- **Окно с сужением требует монотонности** (например, неотрицательных чисел). С отрицательными — префиксные суммы со словарём.
- **Длина окна** — `right - left + 1`.
- **Счётчики в окне:** удаляйте ключ, когда счётчик стал нулём, иначе `Count` врёт.

::::

::::summary

```quiz
id: two-pointers-recall
type: recall
prompt: Как работают два указателя и скользящее окно и когда их применять?
answer: |
  **Два указателя навстречу** (отсортированный массив): сумма мала — `left++`, велика — `right--`; каждый шаг отбрасывает элемент, который не войдёт в ответ. O(n), O(1) памяти. Разворот и палиндром — тот же приём.
  **В одну сторону:** слияние и пересечение отсортированных массивов, O(n + m), не забыть хвосты.
  **Окно фиксированного размера:** `sum += a[i] − a[i − k]`.
  **Окно переменного размера:** расширяем `right`, пока условие нарушено — сужаем `left`, затем обновляем ответ (длина `right − left + 1`). Самая длинная подстрока без повторов — `HashSet`. Кратчайший отрезок с суммой ≥ S — обновлять минимум при сужении.
  **Почему O(n):** оба указателя только растут, каждый элемент входит и выходит один раз.
  **Ограничения:** указатели навстречу — нужна сортировка; окно — монотонность (неотрицательные числа), иначе префиксы со словарём.
  **Middle:** `Dictionary<char, int>` со счётчиками в окне, удаление ключа на нуле.
```

::::

::::test

```quiz
id: test-pointer-move
type: choice
part: "Два указателя в отсортированном массиве"
prompt: Массив отсортирован, a[left] + a[right] меньше target. Что делать?
options:
  - "Сдвинуть left вправо, чтобы взять число побольше"
  - "Сдвинуть right влево"
  - "Сдвинуть оба указателя"
  - "Остановиться: пары нет"
answer: 0
explain: |
  Сумма мала, а `a[left]` даже с наибольшим оставшимся числом не даёт цели. Его можно отбросить.
```

```quiz
id: test-pointer-cost
type: choice
part: "Два указателя в отсортированном массиве"
prompt: Какая сложность у поиска пары с суммой target двумя указателями в отсортированном массиве?
options:
  - "O(n) по времени, O(1) по памяти"
  - "O(n²) по времени"
  - "O(n log n) по времени, O(n) по памяти"
  - "O(log n) по времени"
answer: 0
explain: |
  Каждый шаг сдвигает один указатель, всего не больше n шагов. Дополнительно — две переменные.
```

```quiz
id: test-pointer-out
type: output
part: "Два указателя в отсортированном массиве"
prompt: Что выведет код?
code: |
  var a = new[] { 1, 2, 3, 4, 6 };
  int left = 0, right = a.Length - 1, steps = 0;
  while (left < right)
  {
      steps++;
      int sum = a[left] + a[right];
      if (sum == 6) break;
      if (sum < 6) left++; else right--;
  }
  Console.WriteLine($"{a[left]}+{a[right]} за {steps}");
answer: "2+4 за 3"
explain: |
  1 + 6 = 7 > 6 → right на 4. 1 + 4 = 5 < 6 → left на 2. 2 + 4 = 6 — найдено на третьем шаге.
```

```quiz
id: test-merge-tail
type: find-bug
part: "Два указателя в отсортированном массиве"
prompt: Слияние двух отсортированных массивов иногда теряет элементы. В какой строке ошибка?
code: |
  static List<int> Merge(int[] a, int[] b)
  {
      var r = new List<int>();
      int i = 0, j = 0;
      while (i < a.Length && j < b.Length)
          r.Add(a[i] <= b[j] ? a[i++] : b[j++]);
      return r;
  }
answer: 7
explain: |
  Когда один массив кончился, остаток второго не копируется. Перед `return` нужны циклы, дописывающие хвосты `a` и `b`.
```

```quiz
id: test-merge-cost
type: choice
part: "Два указателя в отсортированном массиве"
prompt: Какая сложность у слияния двух отсортированных массивов длины n и m двумя указателями?
options:
  - "O(n + m)"
  - "O(n · m)"
  - "O((n + m) log(n + m))"
  - "O(1)"
answer: 0
explain: |
  Каждый элемент попадает в результат один раз. Сортировка склеенного массива была бы O((n + m) log(n + m)).
```

```quiz
id: test-window-what
type: choice
part: "Скользящее окно"
prompt: Для каких задач подходит скользящее окно?
options:
  - "Для задач про непрерывный подотрезок массива или подстроку"
  - "Для поиска элемента в дереве"
  - "Для сортировки массива"
  - "Для задач про произвольные подмножества элементов"
answer: 0
explain: |
  Окно — непрерывный отрезок `[left, right]`. Подмножества, где элементы берутся не подряд, окном не перебрать.
```

```quiz
id: test-window-update
type: output
part: "Скользящее окно"
prompt: Что выведет код?
code: |
  var a = new[] { 1, 2, 3, 4, 5 };
  int k = 2, sum = a[0] + a[1];
  var sums = new List<int> { sum };
  for (int i = k; i < a.Length; i++)
  {
      sum += a[i] - a[i - k];
      sums.Add(sum);
  }
  Console.WriteLine(string.Join(",", sums));
answer: "3,5,7,9"
explain: |
  Каждое окно из двух соседних: 1+2, 2+3, 3+4, 4+5. Сумма обновляется добавлением нового и вычитанием вышедшего.
```

```quiz
id: test-window-len
type: choice
part: "Скользящее окно"
prompt: Как вычислить длину окна [left, right], если оба конца включены?
options:
  - "right − left + 1"
  - "right − left"
  - "right + left"
  - "right − left − 1"
answer: 0
explain: |
  Окно `[2, 4]` содержит индексы 2, 3, 4 — три элемента: 4 − 2 + 1.
```

```quiz
id: test-window-neg
type: choice
part: "Скользящее окно"
prompt: Почему окно с сужением не подходит для «кратчайшего подмассива с суммой ≥ S», если в массиве есть отрицательные числа?
options:
  - "Сужение слева может увеличить сумму, и правило «сужай, пока сумма достаточна» перестаёт быть верным"
  - "Отрицательные числа нельзя складывать с int"
  - "Окно не работает с массивами, только со строками"
  - "Окно всегда подходит"
answer: 0
explain: |
  С неотрицательными числами расширение только увеличивает сумму, а сужение только уменьшает. Отрицательное число ломает эту монотонность.
```

```quiz
id: test-unique-out
type: output
part: "Скользящее окно"
prompt: Что выведет код?
code: |
  var s = "abba";
  var inWindow = new HashSet<char>();
  int left = 0, best = 0;
  for (int right = 0; right < s.Length; right++)
  {
      while (inWindow.Contains(s[right]))
          inWindow.Remove(s[left++]);
      inWindow.Add(s[right]);
      best = Math.Max(best, right - left + 1);
  }
  Console.WriteLine($"{best} {left}");
answer: "2 2"
explain: |
  Вторая b выталкивает a и первую b (left = 2). Последняя a уже не в окне, она добавляется к «b». Лучшая длина 2 («ab» или «ba»).
```

```quiz
id: test-counter-window
type: choice
part: "Скользящее окно"
level: middle
prompt: "Окно хранит счётчики символов в Dictionary<char, int>. Символ выходит слева, и его счётчик становится 0. Что сделать?"
options:
  - "Удалить ключ, чтобы Count словаря оставался числом различных символов в окне"
  - "Оставить ключ со значением 0"
  - "Очистить весь словарь"
  - "Сбросить left в 0"
answer: 0
explain: |
  Ключ с нулём всё ещё считается в `Count`, и проверка «не больше k различных» начнёт ошибаться.
```

```quiz
id: test-min-window
type: choice
part: "Скользящее окно"
level: middle
prompt: В задаче «кратчайший подмассив с суммой ≥ S» когда обновлять ответ?
options:
  - "При каждом сужении, пока сумма ещё не меньше S"
  - "Только после полного прохода по массиву"
  - "При каждом расширении окна"
  - "Только когда left = 0"
answer: 0
explain: |
  Пока условие выполняется, окно корректно, и каждое сужение может дать более короткий ответ.
```

::::
