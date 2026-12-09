---
id: csharp.algorithms.recursion
title: Рекурсия
level: junior
tracks: [backend, fullstack]
minutes: 40
order: 6
requires: [csharp.algorithms.sorting-search, csharp.basics.methods]
quickCheck: [base-case, fact-out, memo-why, subsets-count]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-countdown
type: output
prompt: Что выведет код?
code: |
  Countdown(3);

  static void Countdown(int n)
  {
      if (n == 0)
      {
          Console.Write("старт");
          return;
      }
      Console.Write(n + " ");
      Countdown(n - 1);
  }
answer: "3 2 1 старт"
explain: |
  Метод печатает n и вызывает сам себя с n − 1. Когда n доходит до 0, срабатывает условие остановки.
variants:
  - code: |
      Up(3);

      static void Up(int n)
      {
          if (n == 0)
              return;
          Up(n - 1);
          Console.Write(n + " ");
      }
    answer: "1 2 3"
    explain: |
      Печать стоит после рекурсивного вызова. Сначала вызовы доходят до 0, а печать выполняется на обратном пути: 1, 2, 3.
```

::::

::::part Как работает рекурсия

### Метод, который вызывает сам себя

**Рекурсия** — когда метод решает задачу, вызывая сам себя для задачи **поменьше**. Это удобно, когда задача естественно делится на такие же подзадачи: папка состоит из файлов и папок, дерево — из поддеревьев, отсортировать массив = отсортировать две половины и слить.

У любой рекурсии две части:

1. **Базовый случай** — задача настолько маленькая, что ответ известен сразу. Здесь рекурсия останавливается.
2. **Рекурсивный шаг** — свести задачу к меньшей того же вида и вызвать себя.

```csharp
static long Factorial(int n)
{
    if (n <= 1)
        return 1;                 // базовый случай: 0! = 1! = 1
    return n * Factorial(n - 1);  // n! = n · (n − 1)!
}
```

### Что происходит в памяти

Каждый вызов метода получает свою **запись на стеке вызовов** (stack frame): параметры, локальные переменные и адрес, куда вернуться. `Factorial(4)` не может закончиться, пока не вернёт результат `Factorial(3)`, тот ждёт `Factorial(2)` и так далее:

```
Factorial(4) ждёт 4 · Factorial(3)
  Factorial(3) ждёт 3 · Factorial(2)
    Factorial(2) ждёт 2 · Factorial(1)
      Factorial(1) = 1          ← базовый случай
    Factorial(2) = 2 · 1 = 2
  Factorial(3) = 3 · 2 = 6
Factorial(4) = 4 · 6 = 24
```

Сначала вызовы «спускаются» до базового случая, потом результаты «поднимаются» обратно. Поэтому код **после** рекурсивного вызова выполняется в обратном порядке.

### Переполнение стека

Стек небольшой — около 1 МБ на поток. Если базового случая нет или он не достигается, вызовы копятся до тех пор, пока стек не кончится, и процесс падает с `StackOverflowException`. Это исключение **нельзя поймать** `catch` — приложение просто завершается.

Даже правильная рекурсия опасна, если глубина большая: рекурсивный обход списка из миллиона элементов переполнит стек. Правило: глубина рекурсии должна быть небольшой — O(log n) (деление пополам) или ограниченная структурой данных (высота дерева).

### Рекурсия или цикл

Любую рекурсию можно переписать циклом, иногда — с явным стеком (`Stack<T>`). Цикл не тратит стек вызовов и обычно быстрее. Рекурсию выбирают, когда она заметно **понятнее**: деревья, разбор вложенных структур, перебор вариантов. Факториал и сумму массива на практике пишут циклом.

C# не гарантирует **оптимизацию хвостовой рекурсии** (когда рекурсивный вызов — последнее действие и кадр можно переиспользовать). Не рассчитывайте, что глубокая рекурсия «превратится в цикл» сама.

```quiz
id: base-case
type: choice
prompt: Что произойдёт при вызове Sum(5)?
code: |
  static int Sum(int n) => n + Sum(n - 1);
options:
  - "StackOverflowException: нет базового случая, рекурсия не останавливается"
  - "Вернёт 15"
  - "Вернёт 0"
  - "Ошибка компиляции"
answer: 0
explain: |
  Без условия остановки вызовы идут к отрицательным числам бесконечно, пока не кончится стек. Нужно `n <= 0 ? 0 : n + Sum(n - 1)`.
variants:
  - prompt: Что произойдёт при вызове Count(4)?
    code: |
      static int Count(int n) => n == 0 ? 0 : 1 + Count(n - 2);
    options:
      - "Вернёт 2"
      - "StackOverflowException"
      - "Вернёт 4"
      - "Ошибка компиляции"
    answer: 0
    explain: |
      4 → 2 → 0: базовый случай достигнут, результат 1 + 1 + 0 = 2. А `Count(3)` пропустил бы ноль (3 → 1 → −1 → …) и переполнил стек.
```

```quiz
id: fact-out
type: output
prompt: Что выведет код?
code: |
  Console.WriteLine(F(4));

  static int F(int n)
  {
      if (n <= 1) return 1;
      return n * F(n - 1);
  }
answer: "24"
explain: |
  4 · 3 · 2 · 1 = 24. Вызовы спускаются до F(1), потом произведения поднимаются обратно.
variants:
  - code: |
      Console.WriteLine(S(new[] { 3, 1, 4 }, 0));

      static int S(int[] a, int i) => i == a.Length ? 0 : a[i] + S(a, i + 1);
    answer: "8"
    explain: |
      Сумма элемента i и суммы остатка. На индексе 3 (длина массива) возвращается 0. Итого 3 + 1 + 4.
```

```quiz
id: stack-overflow-catch
type: choice
prompt: Можно ли поймать StackOverflowException в catch и продолжить работу?
options:
  - "Нет: в .NET процесс завершается, catch не срабатывает"
  - "Да, как любое другое исключение"
  - "Да, но только в блоке finally"
  - "Да, если вызвать GC.Collect()"
answer: 0
explain: |
  Переполнение стека не даёт безопасно выполнить обработчик. Поэтому глубину рекурсии контролируют заранее.
```

::::

::::part Рекурсивные приёмы

### Разделяй и властвуй

Задачу делят на части, решают каждую рекурсивно и объединяют результаты. Примеры: сортировка слиянием, бинарный поиск, быстрое возведение в степень.

**Быстрое возведение в степень.** xⁿ наивно — n умножений. Но x¹⁰ = (x⁵)², x⁵ = x · (x²)². Если n чётное — возводим в степень n/2 и умножаем результат сам на себя; если нечётное — ещё одно умножение на x. Степень делится пополам на каждом шаге — O(log n) умножений и глубина log n.

```csharp
static long Pow(long x, int n)
{
    if (n == 0)
        return 1;
    long half = Pow(x, n / 2);  // один вызов, а не два
    return n % 2 == 0 ? half * half : half * half * x;
}
```

Важно вызвать `Pow(x, n / 2)` **один раз** и сохранить результат. `Pow(x, n / 2) * Pow(x, n / 2)` снова даст O(n) вызовов.

### Повторные вычисления и мемоизация

Числа Фибоначчи: F(n) = F(n − 1) + F(n − 2). Прямая рекурсия красива, но ужасно медленна:

```csharp
static long Fib(int n) => n < 2 ? n : Fib(n - 1) + Fib(n - 2);
```

`Fib(5)` вызывает `Fib(3)` дважды, `Fib(2)` — трижды. Число вызовов растёт как 2ⁿ: `Fib(50)` будет считаться минуты.

**Мемоизация** — запоминать уже посчитанные ответы и не считать их снова:

```csharp
static long Fib(int n, Dictionary<int, long> memo)
{
    if (n < 2)
        return n;
    if (memo.TryGetValue(n, out long known))
        return known;  // уже считали
    long result = Fib(n - 1, memo) + Fib(n - 2, memo);
    memo[n] = result;  // запомнили
    return result;
}
```

Каждое F(k) считается один раз — O(n). Это первый шаг к **динамическому программированию**: решать задачу через ответы на подзадачи, сохраняя их. Ещё проще — цикл снизу вверх с двумя переменными: O(n) времени, O(1) памяти.

### Перебор с возвратом (backtracking)

Задачи «перечислите все варианты»: все подмножества, все перестановки, все расстановки. Строим решение по шагам: на каждом шаге **выбираем** вариант, рекурсивно идём дальше, потом **отменяем** выбор и пробуем следующий.

Все подмножества `[1, 2, 3]`: для каждого элемента решаем — брать или не брать.

```csharp
static void Subsets(int[] a, int i, List<int> current, List<List<int>> result)
{
    if (i == a.Length)
    {
        result.Add(new List<int>(current));  // копия! current ещё изменится
        return;
    }
    Subsets(a, i + 1, current, result);      // не берём a[i]
    current.Add(a[i]);                       // берём a[i]
    Subsets(a, i + 1, current, result);
    current.RemoveAt(current.Count - 1);     // отменяем выбор
}
```

Шаг за шагом:

1. Для каждого индекса две ветки: без элемента и с ним.
2. Дойдя до конца массива, сохраняем **копию** текущего набора: сам список `current` мы продолжим менять.
3. После ветки «с элементом» удаляем его — возвращаем `current` в состояние до выбора.

Подмножеств 2ⁿ, перестановок n!. Такие алгоритмы годятся только для маленьких n (до 20 и до 10 соответственно), зато глубина рекурсии всего n.

```quiz
id: memo-why
type: choice
prompt: Почему наивная рекурсия Fib(n) = Fib(n − 1) + Fib(n − 2) работает так медленно?
options:
  - "Одни и те же значения пересчитываются много раз, число вызовов растёт как 2ⁿ"
  - "Рекурсия в C# всегда медленнее цикла в n раз"
  - "Числа Фибоначчи не помещаются в long"
  - "Каждый вызов выделяет массив"
answer: 0
explain: |
  Дерево вызовов ветвится надвое, и одинаковые поддеревья считаются заново. Мемоизация или цикл дают O(n).
variants:
  - prompt: Почему в быстром возведении в степень пишут half = Pow(x, n / 2) и затем half * half, а не Pow(x, n / 2) * Pow(x, n / 2)?
    options:
      - "Два вызова удваивают работу на каждом уровне, и сложность снова становится O(n) вместо O(log n)"
      - "Два вызова дают неверный результат"
      - "Компилятор не разрешает два рекурсивных вызова в одном выражении"
      - "Разницы нет"
    answer: 0
    explain: |
      Один вызов на уровень — log n вызовов. Два вызова на уровень — 2^(log n) = n вызовов.
```

```quiz
id: subsets-count
type: output
prompt: Что выведет код?
code: |
  var result = new List<string>();
  Gen("", 0, 3, result);
  Console.WriteLine(result.Count + " " + result[^1]);

  static void Gen(string prefix, int i, int n, List<string> result)
  {
      if (i == n)
      {
          result.Add(prefix);
          return;
      }
      Gen(prefix + "0", i + 1, n, result);
      Gen(prefix + "1", i + 1, n, result);
  }
answer: "8 111"
explain: |
  На каждой из трёх позиций две ветки — 2³ = 8 строк. Ветка «1» идёт второй, поэтому последней получается «111».
variants:
  - code: |
      int count = 0;
      Perm("", "abc", ref count);
      Console.WriteLine(count);

      static void Perm(string done, string left, ref int count)
      {
          if (left.Length == 0)
          {
              count++;
              return;
          }
          for (int i = 0; i < left.Length; i++)
              Perm(done + left[i], left.Remove(i, 1), ref count);
      }
    answer: "6"
    explain: |
      Первую букву можно выбрать тремя способами, вторую — двумя, третью — одним: 3! = 6 перестановок.
```

```quiz
id: copy-current
type: find-bug
prompt: Метод должен собрать все подмножества, но в результате оказываются одни пустые списки. В какой строке ошибка?
code: |
  static void Subsets(int[] a, int i, List<int> cur, List<List<int>> res)
  {
      if (i == a.Length)
      {
          res.Add(cur);
          return;
      }
      Subsets(a, i + 1, cur, res);
      cur.Add(a[i]);
      Subsets(a, i + 1, cur, res);
      cur.RemoveAt(cur.Count - 1);
  }
answer: 5
explain: |
  В результат добавляется ссылка на один и тот же список `cur`, который потом опустошается откатами. Нужна копия: `res.Add(new List<int>(cur))`.
```

:::level middle

### Рекурсия на явном стеке

Глубокую рекурсию (обход большого графа, дерева-«палки») переписывают на `Stack<T>`: кладём в стек начальную задачу, в цикле достаём задачу, обрабатываем и кладём подзадачи. Память — в куче, а не на стеке вызовов, и переполнения нет.

### Мемоизация и динамика

Мемоизация — «сверху вниз»: рекурсия плюс кэш. Динамическое программирование «снизу вверх» — заполнить таблицу ответов в цикле, начиная с маленьких подзадач. Классика: число способов подняться по лестнице шагами 1 и 2 (это снова Фибоначчи), размен монет, наибольшая общая подпоследовательность. Ключевой вопрос: «как ответ для n выражается через ответы для меньших n?»

```quiz
id: explicit-stack
type: choice
level: middle
prompt: Как обойти структуру глубиной в миллион уровней без StackOverflowException?
options:
  - "Переписать обход циклом с явным Stack<T>: данные лежат в куче, а не на стеке вызовов"
  - "Обернуть рекурсию в try/catch"
  - "Объявить метод static"
  - "Рассчитывать на оптимизацию хвостовой рекурсии"
answer: 0
explain: |
  `StackOverflowException` нельзя поймать, а хвостовая оптимизация в C# не гарантирована. Явный стек ограничен только памятью кучи.
```

:::

::::

::::practice

```quiz
id: pow-task
type: code
lang: csharp
prompt: |
  Допишите метод `Pow`: он возводит `x` в неотрицательную степень `n` за O(log n) умножений — быстрым возведением в степень. `Math.Pow` не используйте. Тест возводит в степень порядка миллиарда — простой цикл не уложится в лимит.
starter: |
  public static class Power
  {
      public static long Pow(long x, int n)
      {
      }
  }
tests: |
  Assert.Equal(1L, Power.Pow(5, 0));
  Assert.Equal(1024L, Power.Pow(2, 10));
  Assert.Equal(-27L, Power.Pow(-3, 3));
  Assert.Equal(1L, Power.Pow(1, 1_000_000_000));
  Assert.Equal(1L, Power.Pow(-1, 1_000_000_000));
  Assert.Equal(-1L, Power.Pow(-1, 999_999_999));
  Assert.Equal(1L << 62, Power.Pow(2, 62));
solution: |
  public static class Power
  {
      public static long Pow(long x, int n)
      {
          if (n == 0)
              return 1;
          long half = Pow(x, n / 2);
          return n % 2 == 0 ? half * half : half * half * x;
      }
  }
explain: |
  Степень делится пополам на каждом вызове: для миллиарда — около 30 вызовов. Результат половины сохраняется в переменной и используется дважды, второй рекурсивный вызов не нужен.
variants:
  - prompt: |
      Допишите метод `Fib`: он возвращает n-е число Фибоначчи (`Fib(0) = 0`, `Fib(1) = 1`) для `n` до 90. Используйте рекурсию с мемоизацией в словаре — наивная рекурсия для `n = 90` не закончится никогда.
    starter: |
      public static class Numbers
      {
          public static long Fib(int n)
          {
          }
      }
    tests: |
      Assert.Equal(0L, Numbers.Fib(0));
      Assert.Equal(1L, Numbers.Fib(1));
      Assert.Equal(55L, Numbers.Fib(10));
      Assert.Equal(2_880_067_194_370_816_120L, Numbers.Fib(90));
    solution: |
      public static class Numbers
      {
          private static readonly Dictionary<int, long> Memo = new();

          public static long Fib(int n)
          {
              if (n < 2)
                  return n;
              if (Memo.TryGetValue(n, out long known))
                  return known;
              long result = Fib(n - 1) + Fib(n - 2);
              Memo[n] = result;
              return result;
          }
      }
    explain: |
      Каждое значение считается один раз и сохраняется в словаре — O(n) вызовов вместо 2ⁿ. Глубина рекурсии — n, для 90 это безопасно.
```

```quiz
id: subsets-task
type: code
lang: csharp
prompt: |
  Допишите метод `Subsets`: он возвращает все подмножества массива различных чисел. Порядок: сначала ветка «без элемента», потом «с элементом» — так `[1, 2]` даёт `[]`, `[2]`, `[1]`, `[1, 2]`. Используйте перебор с возвратом. Можно добавить свой вспомогательный метод.
starter: |
  public static class Combinatorics
  {
      public static List<List<int>> Subsets(int[] a)
      {
      }
  }
tests: |
  var s = Combinatorics.Subsets(new[] { 1, 2 });
  Assert.Equal(4, s.Count);
  Assert.Equal(new List<int>(), s[0]);
  Assert.Equal(new List<int> { 2 }, s[1]);
  Assert.Equal(new List<int> { 1 }, s[2]);
  Assert.Equal(new List<int> { 1, 2 }, s[3]);
  Assert.Equal(1, Combinatorics.Subsets(new int[0]).Count);
  var big = Combinatorics.Subsets(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 });
  Assert.Equal(1024, big.Count);
  Assert.Equal(10, big[^1].Count);
solution: |
  public static class Combinatorics
  {
      public static List<List<int>> Subsets(int[] a)
      {
          var result = new List<List<int>>();
          Build(a, 0, new List<int>(), result);
          return result;
      }

      private static void Build(int[] a, int i, List<int> current, List<List<int>> result)
      {
          if (i == a.Length)
          {
              result.Add(new List<int>(current));
              return;
          }
          Build(a, i + 1, current, result);
          current.Add(a[i]);
          Build(a, i + 1, current, result);
          current.RemoveAt(current.Count - 1);
      }
  }
explain: |
  Для каждого элемента две ветки. В конце пути сохраняется копия `current`, а после ветки «с элементом» выбор отменяется. Подмножеств 2ⁿ, глубина рекурсии — n.
variants:
  - prompt: |
      Допишите метод `Permutations`: он возвращает все перестановки символов строки без повторяющихся символов, в порядке, в котором символы выбираются слева направо: `"ab"` → `"ab"`, `"ba"`. Используйте рекурсию. Можно добавить свой вспомогательный метод.
    starter: |
      public static class Combinatorics
      {
          public static List<string> Permutations(string s)
          {
          }
      }
    tests: |
      Assert.Equal(new List<string> { "ab", "ba" }, Combinatorics.Permutations("ab"));
      Assert.Equal(new List<string> { "abc", "acb", "bac", "bca", "cab", "cba" }, Combinatorics.Permutations("abc"));
      Assert.Equal(new List<string> { "" }, Combinatorics.Permutations(""));
      Assert.Equal(5040, Combinatorics.Permutations("abcdefg").Count);
    solution: |
      public static class Combinatorics
      {
          public static List<string> Permutations(string s)
          {
              var result = new List<string>();
              Build("", s, result);
              return result;
          }

          private static void Build(string done, string left, List<string> result)
          {
              if (left.Length == 0)
              {
                  result.Add(done);
                  return;
              }
              for (int i = 0; i < left.Length; i++)
                  Build(done + left[i], left.Remove(i, 1), result);
          }
      }
    explain: |
      На каждом уровне по очереди выбирается следующий символ из оставшихся, и рекурсия продолжает с остатком. Строки неизменяемы, поэтому откат не нужен: каждая ветка получает свои строки. Перестановок n!.
```

::::

::::traps

- **Нет базового случая или он недостижим** — `StackOverflowException`, который не ловится.
- **Глубина рекурсии ограничена стеком** (~1 МБ). Глубина n для большого n опасна — нужен цикл или явный `Stack<T>`.
- **Хвостовая рекурсия в C# не оптимизируется** гарантированно.
- **Повторные вычисления** (наивный Фибоначчи) — мемоизация или цикл.
- **Один рекурсивный вызов вместо двух одинаковых** — сохраняйте результат в переменную.
- **Backtracking:** сохраняйте **копию** текущего решения и отменяйте выбор после ветки.
- **2ⁿ и n!** растут очень быстро — перебор только для маленьких n.

::::

::::summary

```quiz
id: recursion-recall
type: recall
prompt: Как устроена рекурсия, чем она опасна и какие приёмы на ней строятся?
answer: |
  **Устройство:** базовый случай + рекурсивный шаг к меньшей задаче. Каждый вызов — кадр на стеке вызовов; сначала спуск до базового случая, потом подъём результатов (код после вызова выполняется в обратном порядке).
  **Опасность:** нет базового случая или большая глубина — `StackOverflowException`, его нельзя поймать. Стек ~1 МБ, хвостовая оптимизация не гарантирована. Глубина должна быть O(log n) или высотой структуры; иначе цикл / явный `Stack<T>`.
  **Разделяй и властвуй:** слияние, бинарный поиск, быстрое возведение в степень — `half = Pow(x, n/2)`, один вызов, O(log n).
  **Мемоизация:** наивный Фибоначчи — 2ⁿ вызовов; словарь уже посчитанных — O(n); цикл снизу вверх — O(1) памяти. Это основа динамического программирования.
  **Backtracking:** выбрать → рекурсия → отменить выбор; сохранять копию решения. Подмножества 2ⁿ, перестановки n!.
```

::::

::::test

```quiz
id: test-two-parts
type: multi
part: "Как работает рекурсия"
prompt: Что обязательно должно быть в корректной рекурсивной функции?
options:
  - "Базовый случай, на котором рекурсия останавливается"
  - "Рекурсивный вызов для задачи меньшего размера"
  - "Блок try/catch для StackOverflowException"
  - "Ключевое слово static"
answer: [0, 1]
explain: |
  Без базового случая рекурсия бесконечна, без уменьшения задачи базовый случай не будет достигнут. `StackOverflowException` поймать нельзя.
```

```quiz
id: test-order-print
type: output
part: "Как работает рекурсия"
prompt: Что выведет код?
code: |
  Show(3);

  static void Show(int n)
  {
      if (n == 0) return;
      Console.Write(n);
      Show(n - 1);
      Console.Write(n);
  }
answer: "321123"
explain: |
  Первая печать выполняется при спуске (3, 2, 1), вторая — при подъёме в обратном порядке (1, 2, 3).
variants:
  - code: |
      Show(2);

      static void Show(int n)
      {
          if (n == 0)
          {
              Console.Write("*");
              return;
          }
          Console.Write(n);
          Show(n - 1);
          Console.Write(n);
      }
    answer: "21*12"
    explain: |
      Спуск печатает 2 и 1, базовый случай — звёздочку, подъём — 1 и 2.
```

```quiz
id: test-frame
type: choice
part: "Как работает рекурсия"
prompt: Где хранятся параметры и локальные переменные каждого рекурсивного вызова?
options:
  - "В отдельном кадре на стеке вызовов для каждого вызова"
  - "В одной общей области для всех вызовов"
  - "В куче, в объекте метода"
  - "В статических полях класса"
answer: 0
explain: |
  У каждого вызова своя копия параметров и локальных переменных. Поэтому `n` в разных уровнях рекурсии разное.
```

```quiz
id: test-depth
type: choice
part: "Как работает рекурсия"
prompt: Почему рекурсивная сумма связного списка из миллиона узлов — плохая идея?
options:
  - "Глубина рекурсии будет миллион, и стек вызовов переполнится"
  - "Рекурсия не умеет работать со списками"
  - "Сумма получится неверной"
  - "Это займёт O(n²) времени"
answer: 0
explain: |
  Каждый узел — ещё один кадр стека. Для такой глубины нужен обычный цикл.
```

```quiz
id: test-missing-base
type: find-bug
part: "Как работает рекурсия"
prompt: Метод должен вернуть сумму цифр числа, но вызывает StackOverflowException. В какой строке ошибка?
code: |
  static int DigitSum(int n)
  {
      return n % 10 + DigitSum(n / 10);
  }
answer: 3
explain: |
  Нет базового случая: `n / 10` дойдёт до 0, и рекурсия продолжится с нулём бесконечно. Нужно `if (n == 0) return 0;` перед возвратом.
```

```quiz
id: test-tail
type: choice
part: "Как работает рекурсия"
prompt: Гарантирует ли C# оптимизацию хвостовой рекурсии?
options:
  - "Нет, на неё нельзя рассчитывать"
  - "Да, всегда"
  - "Да, если метод помечен static"
  - "Да, в режиме Release"
answer: 0
explain: |
  JIT иногда делает такую оптимизацию, но язык её не обещает. Глубокую рекурсию переписывают циклом.
```

```quiz
id: test-fib-calls
type: output
part: "Рекурсивные приёмы"
prompt: Что выведет код?
code: |
  int calls = 0;
  Fib(5);
  Console.WriteLine(calls);

  int Fib(int n)
  {
      calls++;
      return n < 2 ? n : Fib(n - 1) + Fib(n - 2);
  }
answer: "15"
explain: |
  Наивная рекурсия для n = 5 делает 15 вызовов, и это число растёт экспоненциально: для n = 30 — больше двух миллионов.
```

```quiz
id: test-memo
type: choice
part: "Рекурсивные приёмы"
prompt: Что такое мемоизация?
options:
  - "Сохранение результатов уже решённых подзадач, чтобы не вычислять их повторно"
  - "Удаление рекурсии из кода"
  - "Хранение стека вызовов в куче"
  - "Ограничение глубины рекурсии"
answer: 0
explain: |
  Кэш ответов превращает экспоненциальную рекурсию с повторами в линейную.
```

```quiz
id: test-pow
type: choice
part: "Рекурсивные приёмы"
prompt: Сколько рекурсивных вызовов сделает быстрое возведение в степень для n = 1 000 000?
options:
  - "Около 20"
  - "Около 1 000"
  - "Около 500 000"
  - "Около 1 000 000"
answer: 0
explain: |
  Степень делится пополам на каждом вызове, 2²⁰ ≈ 1 000 000.
```

```quiz
id: test-backtrack-undo
type: choice
part: "Рекурсивные приёмы"
prompt: Зачем в переборе с возвратом после рекурсивного вызова удаляют последний добавленный элемент?
options:
  - "Чтобы вернуть текущее решение в состояние до выбора и попробовать следующий вариант"
  - "Чтобы освободить память"
  - "Чтобы избежать StackOverflowException"
  - "Чтобы отсортировать результат"
answer: 0
explain: |
  Один и тот же список используется всеми ветками. Без отката выбор одной ветки «протечёт» в соседние.
```

```quiz
id: test-perm-count
type: choice
part: "Рекурсивные приёмы"
prompt: Сколько перестановок у 5 различных элементов и сколько подмножеств?
options:
  - "120 перестановок и 32 подмножества"
  - "25 перестановок и 10 подмножеств"
  - "32 перестановки и 120 подмножеств"
  - "5 перестановок и 5 подмножеств"
answer: 0
explain: |
  Перестановок 5! = 120, подмножеств 2⁵ = 32.
```

```quiz
id: test-explicit-stack
type: choice
part: "Рекурсивные приёмы"
level: middle
prompt: Чем обход с явным Stack<T> лучше рекурсии для очень глубоких структур?
options:
  - "Данные стека лежат в куче, поэтому глубина ограничена памятью, а не размером стека вызовов"
  - "Он всегда быстрее в n раз"
  - "Он обходит элементы в другом порядке"
  - "Он не требует памяти"
answer: 0
explain: |
  Стек вызовов около 1 МБ, а куча — гигабайты. Явный стек убирает риск `StackOverflowException`.
```

```quiz
id: test-dp
type: choice
part: "Рекурсивные приёмы"
level: middle
prompt: Чем динамическое программирование «снизу вверх» отличается от мемоизации?
options:
  - "Таблица ответов заполняется циклом от маленьких подзадач к большим, без рекурсии"
  - "Оно не сохраняет ответы подзадач"
  - "Оно работает только с числами Фибоначчи"
  - "Оно использует перебор всех вариантов"
answer: 0
explain: |
  Мемоизация — рекурсия сверху вниз с кэшем. Снизу вверх — цикл без риска переполнить стек.
```

::::
