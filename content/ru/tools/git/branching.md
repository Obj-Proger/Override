---
id: tools.git.branching
title: Слияние, rebase и командная работа
level: junior
tracks: [backend, fullstack, frontend]
minutes: 45
order: 2
requires: [tools.git.basics]
quickCheck: [fast-forward, merge-vs-rebase, golden-rule, conflict-markers]
testMinutes: 6
---

::::warmup

```quiz
id: warmup-parallel
type: choice
prompt: Двое разработчиков неделю работали в своих ветках над разными задачами. Как их работа попадёт в main?
options:
  - "Через слияние (merge) или перенос коммитов (rebase), обычно оформленные как pull request с ревью"
  - "Один скопирует файлы другого поверх своих"
  - "Git сам всё объединит при сохранении файла"
  - "Никак, ветки нельзя объединять"
answer: 0
explain: |
  Объединение веток — ежедневная работа. Важно понимать, как Git объединяет изменения и что делать, если они конфликтуют.
```

::::

::::part Merge

### Fast-forward

Вы создали ветку `feature` от `main` и сделали в ней два коммита. В `main` за это время ничего не появилось. Слияние `feature` в `main` — это просто передвинуть указатель `main` вперёд на последний коммит `feature`. Новых коммитов не создаётся. Это **перемотка** (fast-forward).

```shell
git switch main
git merge feature        # Fast-forward
```

### Трёхстороннее слияние

Если в `main` тоже появились коммиты, ветки **разошлись**. Перемотать нельзя. Git находит **общего предка** (merge base) — последний коммит, который есть в обеих ветках — и сравнивает три версии: предка, `main` и `feature`. Результат записывается в новый **коммит слияния** с двумя родителями.

Правило для каждого фрагмента файла:

- изменён только в одной ветке — берётся это изменение;
- изменён в обеих одинаково — берётся он;
- изменён в обеих по-разному — **конфликт**.

`git merge --no-ff feature` создаёт коммит слияния даже там, где возможна перемотка: в истории видно, что эти коммиты были отдельной задачей.

### Конфликты

При конфликте Git останавливается и вставляет в файл **маркеры**:

```text
<<<<<<< HEAD
decimal discount = total * 0.10m;
=======
decimal discount = total >= 1000 ? total * 0.15m : 0;
>>>>>>> feature
```

Между `<<<<<<<` и `=======` — версия текущей ветки, между `=======` и `>>>>>>>` — вливаемой. Разрешить конфликт — значит отредактировать файл так, как должно быть (не обязательно выбрав одну из версий), удалить маркеры, затем:

```shell
git add Discount.cs
git commit               # завершить слияние
git merge --abort        # или отменить слияние целиком
```

После разрешения конфликта обязательно собрать проект и прогнать тесты: Git проверяет только текст, а не смысл. Два изменения без текстового конфликта тоже могут вместе сломать логику.

```quiz
id: fast-forward
type: choice
prompt: В main нет новых коммитов с момента создания ветки feature. Что сделает git merge feature в main?
options:
  - "Перемотку: просто передвинет main на последний коммит feature, без коммита слияния"
  - "Создаст коммит слияния с двумя родителями"
  - "Вызовет конфликт"
  - "Удалит ветку feature"
answer: 0
explain: |
  История линейная, объединять нечего. `--no-ff` заставил бы создать коммит слияния.
variants:
  - prompt: Что такое общий предок (merge base) двух веток?
    options:
      - "Последний коммит, который входит в историю обеих веток"
      - "Самый первый коммит репозитория"
      - "Последний коммит main"
      - "Коммит слияния"
    explain: |
      С ним сравниваются обе ветки при трёхстороннем слиянии.
```

```quiz
id: conflict-markers
type: choice
prompt: Что находится между маркерами <<<<<<< HEAD и ======= при конфликте слияния?
options:
  - "Версия фрагмента из текущей ветки"
  - "Версия из вливаемой ветки"
  - "Версия общего предка"
  - "Правильный результат"
answer: 0
explain: |
  После `=======` и до `>>>>>>>` — версия вливаемой ветки. Итог решает человек.
variants:
  - prompt: Конфликт в файле разрешён, маркеры удалены. Что нужно сделать дальше?
    options:
      - "git add для файла, затем git commit, чтобы завершить слияние; и прогнать сборку и тесты"
      - "git merge ещё раз"
      - "git reset --hard"
      - "Ничего, слияние завершится само"
    explain: |
      `git add` отмечает конфликт как разрешённый.
```

::::

::::part Rebase

### Перенос коммитов

**Rebase** переносит коммиты ветки так, будто она начата от другого коммита. Пока вы работали в `feature`, в `main` появились коммиты. После

```shell
git switch feature
git rebase main
```

Git берёт ваши коммиты (`A`, `B`), временно откладывает их, ставит `feature` на конец `main` и **заново применяет** их по одному. Получаются **новые** коммиты `A'`, `B'` — с тем же содержимым изменений, но другими родителями и хешами. История становится линейной, а слияние `feature` в `main` — перемоткой.

Конфликты при rebase разрешаются **по одному коммиту**: поправили файл, `git add`, `git rebase --continue`. Передумали — `git rebase --abort`.

### Merge или rebase

| | merge | rebase |
|---|---|---|
| История | правдивая, с ветвлениями и коммитами слияния | линейная, «как будто писали последовательно» |
| Хеши существующих коммитов | не меняются | меняются |
| Конфликты | один раз | по каждому коммиту |
| Безопасность в общих ветках | безопасно | опасно |

### Золотое правило

**Не делайте rebase коммитов, которые уже есть у других.** Rebase создаёт новые коммиты вместо старых. Если коллега уже работает поверх старых, их истории разойдутся, и разбираться придётся долго.

Свою личную ветку, которую никто не трогает, можно ребейзить сколько угодно (и потом `git push --force-with-lease`). Общие `main` и `develop` — никогда.

`git pull --rebase` — частый безопасный случай: ваши локальные неотправленные коммиты переносятся поверх свежих коммитов с сервера, без лишних коммитов слияния.

### Интерактивный rebase

`git rebase -i HEAD~4` открывает список последних коммитов, и для каждого можно выбрать действие: `pick` (оставить), `reword` (поменять сообщение), `squash`/`fixup` (склеить с предыдущим), `drop` (удалить), поменять порядок. Так перед отправкой на ревью превращают «wip», «fix», «fix again» в аккуратные коммиты.

### cherry-pick

`git cherry-pick <хеш>` копирует один коммит в текущую ветку (как новый коммит). Типичный случай — перенести исправление из `main` в ветку релиза.

```quiz
id: merge-vs-rebase
type: choice
prompt: Чем rebase отличается от merge по результату?
options:
  - "Rebase переписывает коммиты ветки поверх другой (новые хеши, линейная история), merge сохраняет коммиты и добавляет коммит слияния"
  - "Это одно и то же"
  - "Merge меняет хеши, rebase — нет"
  - "Rebase удаляет коммиты"
answer: 0
explain: |
  Содержимое изменений после rebase то же, но коммиты новые.
variants:
  - prompt: Как продолжить rebase после разрешения конфликта в очередном коммите?
    options:
      - "git add для файлов и git rebase --continue"
      - "git commit -m merge"
      - "git merge --continue"
      - "Начать rebase заново"
    explain: |
      Rebase применяет коммиты по одному, и конфликты разрешаются для каждого.
```

```quiz
id: golden-rule
type: choice
prompt: Почему нельзя делать rebase ветки main, которую уже забрали коллеги?
options:
  - "Rebase заменяет коммиты новыми, и история у коллег разойдётся с историей на сервере"
  - "Rebase не работает с main"
  - "Это замедлит репозиторий"
  - "Можно, это безопасно"
answer: 0
explain: |
  Ребейзить можно только свои коммиты, которых ещё ни у кого нет.
variants:
  - prompt: Что делает git pull --rebase?
    options:
      - "Скачивает новые коммиты и переносит поверх них ваши локальные неотправленные коммиты"
      - "Ребейзит ветку на сервере"
      - "Удаляет локальные коммиты"
      - "То же, что git push --force"
    explain: |
      История остаётся линейной без лишних коммитов слияния, а переписываются только ваши ещё не отправленные коммиты.
```

```quiz
id: squash
type: choice
prompt: Перед ревью в ветке коммиты «add cart», «fix», «wip», «fix again». Как привести историю в порядок?
options:
  - "Интерактивный rebase: склеить мелкие исправления в один осмысленный коммит (squash/fixup)"
  - "Удалить ветку и написать код заново"
  - "git revert для каждого коммита"
  - "Ничего не делать нельзя"
answer: 0
explain: |
  `git rebase -i` переписывает только вашу ветку, поэтому до отправки на общий сервер это безопасно.
```

::::

::::part Командная работа

### Pull request

**Pull request** (в GitLab — merge request) — запрос на слияние ветки в `main` с обсуждением:

1. Создаёте ветку от свежего `main`: `feature/123-cart-discount`.
2. Небольшими коммитами делаете задачу, пушите ветку.
3. Открываете PR: описание — что, зачем, как проверить.
4. CI собирает проект и запускает тесты, коллеги делают **ревью**: замечания, вопросы, предложения.
5. Исправляете замечания новыми коммитами в той же ветке — PR обновится сам.
6. После одобрения и зелёного CI ветку вливают, а затем удаляют.

Хороший PR — небольшой и об одном: 200 строк ревьюят внимательно, 3000 — «LGTM» не глядя.

Способы влить PR на GitHub: **merge commit** (сохранить все коммиты + коммит слияния), **squash and merge** (все коммиты PR склеить в один в `main`), **rebase and merge** (перенести коммиты линейно).

### Модели ветвления

- **GitHub Flow / trunk-based** — одна главная ветка `main`, всегда готовая к выпуску; короткие ветки задач живут часы или дни и вливаются через PR. Незаконченные функции прячут за **флагами функций** (feature flags). Это стандарт для веб-сервисов с частыми выпусками.
- **Git Flow** — ветки `main` (выпуски), `develop` (интеграция), `feature/*`, `release/*`, `hotfix/*`. Подходит для продуктов с редкими версиями (коробочное ПО, мобильные приложения), но тяжеловесна для частых деплоев.

Чем дольше живёт ветка, тем дальше она уходит от `main` и тем больнее слияние. Поэтому ветки держат короткими и регулярно подтягивают в них `main`.

### Защита веток и теги

В настройках репозитория `main` защищают: запрет прямого push, обязательный PR, обязательные проверки CI и одобрение ревьюера.

**Тег** — неподвижная метка на коммите, обычно для версий: `git tag -a v1.4.0 -m "Release 1.4.0"`, `git push origin v1.4.0`. По тегам CI собирает и публикует релизы.

:::level middle

### Как Git находит общего предка

История — ориентированный ациклический граф коммитов (у каждого ссылки на родителей). Общий предок двух коммитов — общий узел их историй, ближайший к ним: `git merge-base main feature`. Если после прошлого слияния ветки снова разошлись, предком будет тот коммит слияния, а не исходная точка ветвления: повторные слияния не конфликтуют на уже объединённых изменениях.

### rerere и стратегии

`git config rerere.enabled true` заставляет Git запоминать, как вы разрешили конфликт, и применять это решение при повторе (частые rebase длинной ветки). Опции слияния `-X ours` / `-X theirs` при конфликте автоматически берут свою или чужую сторону для конфликтующих фрагментов — использовать осознанно.

```quiz
id: merge-base-repeat
type: choice
prompt: Ветку feature уже однажды вливали в main, потом обе ветки продолжили развитие. Что будет общим предком при следующем слиянии?
options:
  - "Прошлый коммит слияния (или последний общий коммит после него), поэтому уже объединённые изменения повторно не конфликтуют"
  - "Исходная точка создания ветки"
  - "Первый коммит репозитория"
  - "Последний коммит main"
answer: 0
explain: |
  Git ищет ближайший общий коммит в графе, а коммит слияния входит в историю обеих веток.
```

:::

```quiz
id: pr-size
type: choice
prompt: Почему pull request стараются делать небольшим?
options:
  - "Небольшие изменения ревьюят внимательно, их проще понять, проверить и откатить"
  - "GitHub ограничивает размер PR 100 строками"
  - "Большие PR не собираются в CI"
  - "Так быстрее работает git"
answer: 0
explain: |
  В огромном PR ошибки проскакивают: ревьюер устаёт и одобряет не глядя.
variants:
  - prompt: Что даёт режим «Squash and merge» при вливании PR?
    options:
      - "Все коммиты PR склеиваются в один коммит в main"
      - "Коммиты PR сохраняются, добавляется коммит слияния"
      - "PR закрывается без слияния"
      - "Ветка ребейзится на main"
    explain: |
      История main получается короткой: одна задача — один коммит.
```

```quiz
id: trunk-based
type: choice
prompt: Команда выпускает веб-сервис по несколько раз в день. Какая модель ветвления подходит?
options:
  - "Trunk-based / GitHub Flow: короткие ветки задач, main всегда готов к выпуску, незаконченное — за флагами функций"
  - "Git Flow с долгими ветками release"
  - "Каждый разработчик работает в своей ветке месяцами"
  - "Без веток, все пушат в main без проверок"
answer: 0
explain: |
  Git Flow удобен для редких версий, для частых деплоев он тяжеловесен.
```

```quiz
id: cherry-pick
type: choice
prompt: Исправление бага уже в main, и его нужно перенести в ветку release/2.3 без остальных изменений main. Что использовать?
options:
  - "git cherry-pick <хеш исправления> в ветке release/2.3"
  - "git merge main в release/2.3"
  - "git rebase main"
  - "git reset --hard main"
answer: 0
explain: |
  Cherry-pick копирует один коммит, merge принёс бы всё, что накопилось в main.
```

::::

::::practice

```quiz
id: merge-base-task
type: code
lang: csharp
prompt: |
  Допишите `CommitGraph` — граф коммитов. `Add(id, params string[] parents)` добавляет коммит (родители уже должны существовать, иначе `ArgumentException`). `Ancestors(id)` — множество самого коммита и всех его предков. `IsAncestor(a, b)` — входит ли `a` в историю `b`. `MergeBase(a, b)` — общий предок, ближайший к обоим: из общих предков выбрать тот, который не является предком другого общего предка (если таких несколько — первый по id, Ordinal; общих нет — `null`). `CanFastForward(target, source)` — можно ли перемотать `target` на `source` (`target` — предок `source`).
starter: |
  public class CommitGraph
  {
      public void Add(string id, params string[] parents)
      {
      }

      public HashSet<string> Ancestors(string id)
      {
      }

      public bool IsAncestor(string a, string b)
      {
      }

      public string? MergeBase(string a, string b)
      {
      }

      public bool CanFastForward(string target, string source)
      {
      }
  }
tests: |
  var g = new CommitGraph();
  g.Add("c1");
  g.Add("c2", "c1");
  g.Add("m1", "c2");
  g.Add("f1", "c2");
  g.Add("m2", "m1");
  g.Add("f2", "f1");
  g.Add("merge", "m2", "f2");
  g.Add("f3", "f2");
  g.Add("m3", "merge");

  Assert.Equal("c2", g.MergeBase("m2", "f2"));
  Assert.Equal("f2", g.MergeBase("m3", "f3"));
  Assert.True(g.IsAncestor("f1", "merge"));
  Assert.False(g.IsAncestor("f3", "m3"));
  Assert.True(g.CanFastForward("c2", "f3"));
  Assert.False(g.CanFastForward("m2", "f2"));
  Assert.Equal(5, g.Ancestors("f3").Count);

  g.Add("orphan");
  Assert.Null(g.MergeBase("orphan", "m3"));
  Assert.Throws<ArgumentException>(() => g.Add("x", "nope"));
solution: |
  public class CommitGraph
  {
      private readonly Dictionary<string, string[]> _parents = new();

      public void Add(string id, params string[] parents)
      {
          foreach (var p in parents)
              if (!_parents.ContainsKey(p)) throw new ArgumentException($"Unknown parent {p}");
          _parents[id] = parents;
      }

      public HashSet<string> Ancestors(string id)
      {
          var seen = new HashSet<string>();
          var stack = new Stack<string>();
          stack.Push(id);
          while (stack.TryPop(out var current))
          {
              if (!seen.Add(current)) continue;
              foreach (var p in _parents[current]) stack.Push(p);
          }
          return seen;
      }

      public bool IsAncestor(string a, string b) => Ancestors(b).Contains(a);

      public string? MergeBase(string a, string b)
      {
          var common = Ancestors(a);
          common.IntersectWith(Ancestors(b));
          return common
              .Where(c => !common.Any(other => other != c && IsAncestor(c, other)))
              .OrderBy(c => c, StringComparer.Ordinal)
              .FirstOrDefault();
      }

      public bool CanFastForward(string target, string source) => IsAncestor(target, source);
  }
explain: |
  После слияния `merge` общим предком `m3` и `f3` становится `f2`, а не `c2`: изменения `f1` и `f2` уже объединены, и повторное слияние их не тронет. Перемотка возможна, только если целевая ветка целиком входит в историю вливаемой.
variants:
  - prompt: |
      Допишите `ThreeWayMerge.Merge(baseLines, ours, theirs)` — построчное трёхстороннее слияние для случая, когда во всех трёх версиях одинаковое число строк (строки меняются, но не добавляются и не удаляются). Для каждой строки: совпадают наша и их — берётся она; изменена только у нас — наша; только у них — их; изменена у обоих по-разному — конфликт, в результат пишутся строки `"<<<<<<< ours"`, наша строка, `"======="`, их строка, `">>>>>>> theirs"`. Возвращает `(List<string> Lines, int Conflicts)`. Разная длина — `ArgumentException`.
    starter: |
      public static class ThreeWayMerge
      {
          public static (List<string> Lines, int Conflicts) Merge(List<string> baseLines, List<string> ours, List<string> theirs)
          {
          }
      }
    tests: |
      var b = new List<string> { "var a = 1;", "var b = 2;", "var c = 3;", "var d = 4;" };
      var ours = new List<string> { "var a = 10;", "var b = 2;", "var c = 30;", "var d = 4;" };
      var theirs = new List<string> { "var a = 1;", "var b = 20;", "var c = 33;", "var d = 4;" };
      var (lines, conflicts) = ThreeWayMerge.Merge(b, ours, theirs);
      Assert.Equal(1, conflicts);
      Assert.Equal(new List<string>
      {
          "var a = 10;", "var b = 20;",
          "<<<<<<< ours", "var c = 30;", "=======", "var c = 33;", ">>>>>>> theirs",
          "var d = 4;",
      }, lines);

      var same = ThreeWayMerge.Merge(new List<string> { "x" }, new List<string> { "y" }, new List<string> { "y" });
      Assert.Equal(0, same.Conflicts);
      Assert.Equal(new List<string> { "y" }, same.Lines);
      Assert.Throws<ArgumentException>(() => ThreeWayMerge.Merge(new List<string> { "x" }, new List<string>(), new List<string> { "x" }));
    solution: |
      public static class ThreeWayMerge
      {
          public static (List<string> Lines, int Conflicts) Merge(List<string> baseLines, List<string> ours, List<string> theirs)
          {
              if (ours.Count != baseLines.Count || theirs.Count != baseLines.Count)
                  throw new ArgumentException("All versions must have the same number of lines");

              var result = new List<string>();
              int conflicts = 0;
              for (int i = 0; i < baseLines.Count; i++)
              {
                  string b = baseLines[i], o = ours[i], t = theirs[i];
                  if (o == t) result.Add(o);
                  else if (o == b) result.Add(t);
                  else if (t == b) result.Add(o);
                  else
                  {
                      conflicts++;
                      result.AddRange(new[] { "<<<<<<< ours", o, "=======", t, ">>>>>>> theirs" });
                  }
              }
              return (result, conflicts);
          }
      }
    explain: |
      Без общего предка нельзя понять, кто из двоих менял строку: у `var b` наша версия совпадает с базой, значит меняли они, и их правка безопасно применяется. Двустороннее сравнение объявило бы конфликтом каждую различающуюся строку. Настоящий Git ещё выравнивает вставленные и удалённые строки алгоритмом diff.
```

```quiz
id: rebase-task
type: code
lang: csharp
prompt: |
  Допишите `RebaseSim.Rebase` — перенос коммитов. Коммит: `Patch(string Id, string File, string Line)` — «записать строку `Line` в файл `File`». `Rebase(baseCommits, branchCommits)` — `branchCommits` переносятся поверх `baseCommits`. Состояние файлов строится применением патчей по порядку (каждый патч перезаписывает содержимое файла). Перенос: для каждого коммита ветки, если его файл уже менялся в `baseCommits` и итоговое содержимое там отличается от строки коммита, — конфликт, rebase останавливается и возвращает `(null, "conflict in <Id>")`. Иначе коммит получает новый id: старый id плюс `'` (`"b1"` → `"b1'"`), и добавляется в результат. Успех — `(список id всей новой истории, "ok")`. Коммит ветки, который в точности совпадает с последним изменением этого файла в базе (тот же файл и строка), пропускается — он уже применён (как cherry-pick, попавший в main).
starter: |
  public record Patch(string Id, string File, string Line);

  public static class RebaseSim
  {
      public static (List<string>? History, string Status) Rebase(List<Patch> baseCommits, List<Patch> branchCommits)
      {
      }
  }
tests: |
  var main = new List<Patch> { new("m1", "readme.md", "v1"), new("m2", "cart.cs", "fix") };
  var feature = new List<Patch> { new("b1", "discount.cs", "10%"), new("b2", "cart.cs", "fix"), new("b3", "readme.md", "v1") };
  var (history, status) = RebaseSim.Rebase(main, feature);
  Assert.Equal("ok", status);
  Assert.Equal(new List<string> { "m1", "m2", "b1'" }, history);

  var conflicting = new List<Patch> { new("b1", "api.cs", "a"), new("b2", "cart.cs", "other") };
  var (h2, s2) = RebaseSim.Rebase(main, conflicting);
  Assert.Null(h2);
  Assert.Equal("conflict in b2", s2);

  var (h3, s3) = RebaseSim.Rebase(new List<Patch>(), feature);
  Assert.Equal(new List<string> { "b1'", "b2'", "b3'" }, h3);
solution: |
  public record Patch(string Id, string File, string Line);

  public static class RebaseSim
  {
      public static (List<string>? History, string Status) Rebase(List<Patch> baseCommits, List<Patch> branchCommits)
      {
          var state = new Dictionary<string, string>();
          var history = new List<string>();
          foreach (var p in baseCommits)
          {
              state[p.File] = p.Line;
              history.Add(p.Id);
          }

          var changedInBase = baseCommits.Select(p => p.File).ToHashSet();
          foreach (var p in branchCommits)
          {
              if (changedInBase.Contains(p.File))
              {
                  if (state[p.File] == p.Line) continue;
                  return (null, $"conflict in {p.Id}");
              }
              history.Add(p.Id + "'");
          }
          return (history, "ok");
      }
  }
explain: |
  Перенесённые коммиты получают новые id: содержимое изменений то же, но родитель другой. Коммиты, чьи изменения уже есть в базе, Git при rebase тоже пропускает. А при конфликте настоящий rebase останавливается на этом коммите и ждёт `git rebase --continue` после правки.
variants:
  - prompt: |
      Допишите `BranchName.Validate` — проверку имени ветки по правилам команды. Формат: `<тип>/<номер>-<описание>`. Тип — один из `feature`, `fix`, `hotfix`, `chore`. Номер — 1–6 цифр. Описание — слова из строчных латинских букв и цифр через одиночный дефис (не начинается и не заканчивается дефисом), длина описания — от 3 до 40 символов. Вернуть список ошибок в фиксированном порядке: `"type"`, `"number"`, `"description"` (только нарушенные), пустой список — имя корректно. Если в имени нет `/` или после номера нет `-` — проверку частей, которые не удалось выделить, считать нарушенной.
    starter: |
      public static class BranchName
      {
          public static List<string> Validate(string name)
          {
          }
      }
    tests: |
      Assert.Equal(new List<string>(), BranchName.Validate("feature/123-cart-discount"));
      Assert.Equal(new List<string>(), BranchName.Validate("hotfix/7-fix-500-on-login"));
      Assert.Equal(new List<string> { "type" }, BranchName.Validate("feat/123-cart"));
      Assert.Equal(new List<string> { "number" }, BranchName.Validate("fix/abc-cart"));
      Assert.Equal(new List<string> { "description" }, BranchName.Validate("fix/12-Cart-Discount"));
      Assert.Equal(new List<string> { "description" }, BranchName.Validate("fix/12-ab"));
      Assert.Equal(new List<string> { "description" }, BranchName.Validate("fix/12-cart--discount"));
      Assert.Equal(new List<string> { "type", "number", "description" }, BranchName.Validate("cart"));
      Assert.Equal(new List<string> { "number", "description" }, BranchName.Validate("chore/1234567"));
    solution: |
      public static class BranchName
      {
          private static readonly HashSet<string> Types = new() { "feature", "fix", "hotfix", "chore" };

          public static List<string> Validate(string name)
          {
              var errors = new List<string>();
              var slash = name.IndexOf('/');
              var type = slash >= 0 ? name[..slash] : null;
              var rest = slash >= 0 ? name[(slash + 1)..] : "";
              var dash = rest.IndexOf('-');
              var number = dash >= 0 ? rest[..dash] : rest;
              var description = dash >= 0 ? rest[(dash + 1)..] : null;

              if (type is null || !Types.Contains(type)) errors.Add("type");
              if (number.Length is < 1 or > 6 || !number.All(char.IsAsciiDigit)) errors.Add("number");
              if (description is null || !ValidDescription(description)) errors.Add("description");
              return errors;
          }

          private static bool ValidDescription(string d)
          {
              if (d.Length is < 3 or > 40) return false;
              var words = d.Split('-');
              return words.All(w => w.Length > 0 && w.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c)));
          }
      }
    explain: |
      Разбиение `Split('-')` даёт пустое слово при двойном дефисе или дефисе на краю — так одна проверка ловит все три случая. Такие правила проверяют хуком на сервере или в CI, чтобы по имени ветки сразу было видно задачу и её тип.
```

::::

::::traps

- **Перемотка не создаёт коммита**, трёхстороннее слияние — создаёт.
- **После конфликта — сборка и тесты**: Git проверяет текст, а не смысл.
- **Rebase создаёт новые коммиты** с новыми хешами.
- **Золотое правило**: не ребейзить то, что уже есть у других.
- **Конфликты при rebase — по каждому коммиту.**
- **Большие PR и долгие ветки** — больные слияния и поверхностное ревью.
- **merge main в release принесёт всё**, а не одно исправление — для этого cherry-pick.

::::

::::summary

```quiz
id: branching-recall
type: recall
prompt: Как объединяют ветки в Git и как работают в команде?
answer: |
  **Merge:** fast-forward (передвинуть указатель), трёхстороннее (общий предок + две версии → коммит слияния с двумя родителями), `--no-ff`. Конфликт — разные изменения одного фрагмента; маркеры `<<<<<<<`/`=======`/`>>>>>>>`; `git add` + `commit` или `merge --abort`; потом сборка и тесты.
  **Rebase:** переприменяет коммиты поверх другой ветки, новые хеши, линейная история; конфликты по коммитам (`--continue`/`--abort`); золотое правило — не ребейзить общее; `pull --rebase`; `rebase -i` (squash, fixup, reword, drop); `cherry-pick`.
  **Команда:** PR (ветка → коммиты → описание → CI + ревью → правки → слияние → удаление ветки), маленькие PR; merge commit / squash / rebase and merge; trunk-based и feature flags vs Git Flow; короткие ветки; защита main; теги версий.
  **Middle:** общий предок в графе (после слияния — коммит слияния), `rerere`, `-X ours/theirs`.
```

::::

::::test

```quiz
id: test-merge-commit-parents
type: choice
part: "Merge"
prompt: Чем коммит слияния отличается от обычного коммита?
options:
  - "У него два родителя — последние коммиты объединённых веток"
  - "У него нет родителя"
  - "Он не содержит файлов"
  - "Его нельзя отменить"
answer: 0
explain: |
  По двум родителям в истории видно, что ветки были объединены.
```

```quiz
id: test-no-ff
type: choice
part: "Merge"
prompt: Зачем вливать ветку с ключом --no-ff, если возможна перемотка?
options:
  - "Чтобы в истории остался коммит слияния, показывающий, что эти коммиты были отдельной задачей"
  - "Чтобы избежать конфликтов"
  - "Чтобы удалить коммиты ветки"
  - "Это ускоряет слияние"
answer: 0
explain: |
  Без него история выглядела бы так, будто коммиты делались прямо в main.
```

```quiz
id: test-conflict-when
type: choice
part: "Merge"
prompt: Когда при трёхстороннем слиянии возникает конфликт?
options:
  - "Когда один и тот же фрагмент изменён в обеих ветках по-разному"
  - "Когда в обеих ветках есть коммиты"
  - "Когда изменены разные файлы"
  - "Когда фрагмент изменён только в одной ветке"
answer: 0
explain: |
  Изменение только с одной стороны Git применяет сам.
```

```quiz
id: test-silent-break
type: choice
part: "Merge"
prompt: Слияние прошло без конфликтов. Может ли код после него не собираться?
options:
  - "Да: например, в одной ветке метод переименовали, а в другой добавили новый вызов старого имени"
  - "Нет, Git это гарантирует"
  - "Только если были конфликты"
  - "Только в C#"
answer: 0
explain: |
  Git сливает текст, а не проверяет смысл. Поэтому после слияния обязательны сборка и тесты, а в PR — CI.
```

```quiz
id: test-rebase-hashes
type: choice
part: "Rebase"
prompt: Что происходит с хешами коммитов ветки после git rebase main?
options:
  - "Они меняются: создаются новые коммиты с другими родителями"
  - "Они не меняются"
  - "Они становятся одинаковыми"
  - "Они удаляются без замены"
answer: 0
explain: |
  Хеш зависит от родителя, а после rebase родитель другой.
```

```quiz
id: test-rebase-abort
type: choice
part: "Rebase"
prompt: Rebase остановился на конфликте, и вы решили вернуть всё как было. Какая команда?
options:
  - "git rebase --abort"
  - "git rebase --continue"
  - "git merge --abort"
  - "git commit"
answer: 0
explain: |
  Ветка вернётся в состояние до начала rebase.
```

```quiz
id: test-rebase-private
type: choice
part: "Rebase"
prompt: Когда rebase безопасен?
options:
  - "Для своих коммитов, которые ещё никто не забрал, например в личной ветке задачи"
  - "Для ветки main"
  - "Для любых веток всегда"
  - "Никогда"
answer: 0
explain: |
  После rebase уже отправленной личной ветки её перезаписывают через `push --force-with-lease`.
```

```quiz
id: test-fixup
type: choice
part: "Rebase"
prompt: Что делает действие fixup в интерактивном rebase?
options:
  - "Склеивает коммит с предыдущим и отбрасывает его сообщение"
  - "Удаляет коммит"
  - "Меняет сообщение коммита"
  - "Переносит коммит в другую ветку"
answer: 0
explain: |
  `squash` делает то же, но предлагает объединить сообщения.
```

```quiz
id: test-pr-update
type: choice
part: "Командная работа"
prompt: Ревьюер оставил замечания к PR. Как их исправить?
options:
  - "Сделать новые коммиты в той же ветке и запушить — PR обновится сам"
  - "Закрыть PR и открыть новый"
  - "Запушить исправления прямо в main"
  - "Удалить ветку"
answer: 0
explain: |
  PR следит за веткой, а не за конкретными коммитами.
```

```quiz
id: test-feature-flag
type: choice
part: "Командная работа"
prompt: Зачем в trunk-based разработке нужны флаги функций?
options:
  - "Чтобы вливать незаконченный код в main, не показывая функцию пользователям"
  - "Чтобы отмечать ветки"
  - "Для подписи коммитов"
  - "Чтобы отключить CI"
answer: 0
explain: |
  Ветки остаются короткими, а функция включается, когда готова.
```

```quiz
id: test-protected
type: choice
part: "Командная работа"
prompt: Что обычно включают в защите ветки main?
options:
  - "Запрет прямого push, обязательный PR, зелёный CI и одобрение ревьюера"
  - "Запрет чтения"
  - "Автоматическое удаление коммитов"
  - "Шифрование файлов"
answer: 0
explain: |
  Так в main попадает только проверенный код.
```

```quiz
id: test-tag
type: choice
part: "Командная работа"
prompt: Чем тег отличается от ветки?
options:
  - "Тег — неподвижная метка на коммите, ветка передвигается с новыми коммитами"
  - "Тег хранит копию файлов"
  - "Ветка неподвижна, тег двигается"
  - "Ничем"
answer: 0
explain: |
  Поэтому теги используют для версий: v1.4.0 всегда указывает на один и тот же коммит.
```

```quiz
id: test-merge-base-cmd
type: choice
part: "Командная работа"
level: middle
prompt: Что выводит git merge-base main feature?
options:
  - "Хеш общего предка двух веток"
  - "Список конфликтов"
  - "Результат слияния"
  - "Имя основной ветки"
answer: 0
explain: |
  С этим коммитом Git сравнивает обе ветки при слиянии.
```

```quiz
id: test-rerere
type: choice
part: "Командная работа"
level: middle
prompt: Что делает настройка rerere.enabled?
options:
  - "Запоминает, как вы разрешили конфликт, и применяет то же решение при его повторе"
  - "Запрещает rebase"
  - "Автоматически удаляет ветки"
  - "Повторяет push при ошибке"
answer: 0
explain: |
  Полезно при частых rebase долгоживущей ветки, когда одни и те же конфликты возникают снова.
```

::::
