# Raptor Language Support

Syntax highlighting for the [Raptor programming language](../README.md) (`.raptor` files) in Visual Studio Code.

This extension provides a TextMate grammar covering:

* Keywords (control flow, declarations, modifiers)
* Built-in primitive types (`i8`, `i16`, `i32`, `i64`, `f32`, `f64`, `bool`, `void`, `string`)
* Strings (with `\"`, `\'`, `\n`, `\t` escapes; other escape sequences are flagged as invalid, matching the compiler's lexer)
* Line comments (`//`)
* Numbers
* Meta statements (`#info`, `#warn`, `#error`, `#log`, `#function`, `#line`, `#filename`, `#filepath`, `#if`, `#else`)
* Module declarations (`module`/`using`)
* `struct` / `enum` / `constraint` declarations, including generic argument lists
* Generic argument lists (`!<...>` and the bare `<...>` form used after declaration names and inside `where` clauses), including arbitrarily nested generics (e.g. `Maybe!<LinkedListItem!<T> mut*>`, `typeof!<fn!<i64, i32>>()`)
* `where` clause constraints
* Enum variant access (`Enum::Variant`) and `case .Variant` switch labels
* Struct/enum literal field labels (`Name { field: value }`)

Raptor does not enforce any casing convention (PascalCase, camelCase, snake_case, etc.) for identifiers, so this grammar does not attempt to infer meaning from identifier casing. Types, functions, and variables are only highlighted specially when the surrounding syntax makes their role unambiguous (e.g. a name immediately followed by `(` is a function/call, a name immediately after `struct`/`enum`/`constraint` is a type).

## Trying it out

1. Open this folder (`raptor-vscode`) in VS Code.
2. Press `F5` to launch an Extension Development Host window.
3. Open any `.raptor` file (e.g. from `TestProject/` or `StandardLibrary/` in this repository) to see highlighting.

Alternatively, copy this folder into your VS Code extensions directory (`%USERPROFILE%\.vscode\extensions` on Windows) and restart VS Code.

## Known limitations

* Because TextMate grammars tokenize one line at a time, constructs where a name is immediately followed by `{` on the *next* line (e.g. `return Vec2\n{ ... }`) won't get the special type-name coloring for that name - it still renders as plain text rather than being colored incorrectly.
* Since generics can use either `!<...>` or a bare `<...>`, and the two are only reliably distinguishable from context, plain `<`/`>` comparison operators are only treated as generics inside recognized positions (right after a `struct`/`enum`/`constraint` name, inside a `where` clause, or already inside a generic argument list) to avoid misinterpreting ordinary comparisons like `x < y`.
