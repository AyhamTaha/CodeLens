# J7: the final stage

## Purpose

Check the whole Java version once more, fix what that finds, and make the documents describe what
exists.

## Two fixes worth understanding

### Drawing only part of a large heap

The limits bound what the *engine* holds, not what the *page* draws. A recursion can keep
thousands of arrays alive, and each element is several elements of HTML.

`HeapViewBuilder` now has a budget of 600 elements (a short array costs at least 10). Arrays the
last step read or wrote are taken first, so what just happened is always visible; the rest follow
in order of creation. The panel says how many are not drawn. Choosing is O(arrays x log arrays).
Trade-off: a student cannot scroll to every array of a very large program.

### Quadratic work after a call

After a call returns, the same line runs again, and values already worked out are kept in a list.
Adding new ones checked the whole list for each: with k values that is k² comparisons in a step.
The step already had a dictionary of the known values, so the check is now O(1) each.
The general lesson: a search inside a loop is the usual place for hidden quadratic time.

## What was not fixed

Several hundred operations written on one line still make steps slow, because a line is evaluated
again after each call returns. The figures are in [the review](../academic/REVIEW.md).

## Questions a professor may ask

- *Why did the tests not find the drawing problem earlier?* They checked that the heap was right,
  with small programs. A limit that protects one layer does not protect the next.
- *Why 600?* It shows six full arrays, more than a lesson needs, and stays quick to draw. It is a
  choice, not a measured optimum.
