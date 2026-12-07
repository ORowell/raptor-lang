# Raptor language cheat sheet (for AI)

Condensed from `README.md`. Declarations are **name first, type second**. Statements end in `;`; `if/while/for/switch` need `(...)` and `{...}`. Comments `//`. Logic ops are `and` / `or` / `!`; there are no implicit casts.

## Files, modules, visibility

```raptor
module MyProj.Stuff;          // exactly one per file, first line; EXE entry must be `module Main;`
using MyProj.Other;           // import (submodules need their own using)
fn Priv() {}                  // private to module (default)
pub fn Pub() {}               // visible to other modules
export fn Lib() {}            // visible to other packages (libs); same as pub otherwise. Types in its signature must be exported too
```

Struct fields: `pub x i32;` (full access), `get x i32;` (read-only outside module), `x i32;` (module-private; blocks outside struct init). Module names in a package must start with the package name (except `Main`).

## Types

`bool i8 i16 i32 i64 f32 f64 void string`. Int literals: `18`, `0x12`, `0b101` (must fit i32). `string` is a UTF-8 struct (use `CStr(s)` to get `i8*` for C). Floats `5.2`.

| Syntax | Meaning |
|--------|---------|
| `T*` | pointer; `T mut*` pointee mutable; `T* mut` pointer variable reassignable |
| `T[5]` | fixed array (stack); init `[1,2,3]` or `[5; 0]` (5 zeros); `len(&arr)` |
| `T[]` | slice (fat pointer); `arr[:]`, `arr[1:3]`, `arr[2:]`, `arr[:3]`; `SliceFromPointer(p, n)` is unsafe |
| `T[+]` | `List!<T>`; `List!<T>()`, `Add!<T>(&l, v)`, `l.count`, `FreeList!<T>(&l)` |
| `fn!<A, B, R>` | function pointer (args..., return last; `void` for none) |
| `Maybe!<T>` | `None` / `Some { val T }` |
| `Result!<T,E>` | `Ok { val T }` / `Error { err E }` |

Bounds are checked on arrays/slices/lists (panic on violation). No pointer arithmetic.

## Variables and mutability

```raptor
x i32 = 5;            // immutable (default)
y i32 mut = 1;  y = 2;
z var = 10;           // inferred, must be initialised
p i32* = &x;  v i32 = *p;
q i32 mut* = &y; *q = 3;   // mut pointer needs a mut target
s S mut = S{...}; s.f = 1;  // struct fields inherit variable mutability
```

Function parameters and return types are never `mut`. Globals are immutable, compile-time-known. Generic args can't be `mut`. Variable must be assigned before use. `x++ / x-- / += -= *= /=` supported (statements evaluate in place, no `++x`).

## Functions

```raptor
fn Add(x i32, y i32) i32 { return x + y; }
fn Log(msg string) { }                       // no return type = void
fn Main() { }  /  fn Main(args string[]) { } // exe entry, module Main
extern printf(str i8*, ...);                 // C function (no body, no overloading, untyped varargs)
fn Sum(nums i32[]) { }                        // Raptor varargs = slice param, call Sum(1,2,3)
fn F(x i32, y i32 = 5) { }                    // default; caller must name it: F(1, y: 2)
fn unsafe Danger() { }                        // callable only inside unsafe(CallUnsafe)
fn Id!<T>(v T) T where addition<T,T,T> { }    // generic + constraint
```

Overloading by parameter types is allowed (non-extern). Every function has a hidden `context` (see below). Defaults must be compile-time constants (or `context.x`).

## Control flow

```raptor
if (a) { } else if (b) { } else { }
for (i in 0..n) { }          // start inclusive, end exclusive, +/-1 chosen at runtime by direction
while (cond) { break; continue; }
switch (x)                    // ints and enums (single-level pointer auto-deref); must be exhaustive or have default (last)
{
  case 1:                    // non-empty body does not fall through; empty case falls into next
  case 2: Do();
  default: {}
}
defer Free!<T>(p);            // runs at scope end (also on return/break/continue), reverse order
panic "message";              // runs context.panicHandler then terminates
```

## Structs

```raptor
struct A { x i32; y B; z i32 = 0; }          // defaults allowed (compile-time)
struct Vec2(x i32, y i32);                   // shorthand, all pub; can add `{ ... }` body for operators
a A = A { x: 1, y: B{...} };                 // all non-default fields required
a2 A = A { x: 2, ..a };                      // spread copies unspecified fields
a.x ;  ptr.x                                  // `.` auto-derefs one pointer level
```

Structs can't contain themselves except through pointers. Not packed; empty struct = 0 bytes. Operator overloads (inside struct body):
`fn operator+(l Vec2*, r Vec2*) Vec2` (also `- * /`), `fn operator==(l T*, r T*) bool` (`!=` derived), `fn operator[](this T*, i i32*, forStore bool) R*` (returns pointer; provide `mut*` overload for writes). First param is a single-level pointer to the struct; params immutable; can't be generic/varargs/void-returning.

## Enums

```raptor
enum Color { Red = 1, Green, Blue }                 // i32-backed
enum Shape { Circle { r f32 }, Rect { w f32, h f32 } }   // tagged union; payload immutable
c Color = Color::Red;   s Shape = Shape::Rect { w: 1.0, h: 2.0 };
switch (s) { case .Circle(r): ...  case .Rect(w, h): ... }   // `.Variant` prefix; extracts bind in order
c as i32                                                       // enum -> i32 cast allowed
```

## Generics, constraints, function pointers

```raptor
struct Box!<T> { v T; }          enum Opt!<T> { A { x T }, B }
fn Id!<T>(v T) T { return v; }   b Box!<i32> = Box!<i32> { v: 1 };   Id!<i32>(5)
```

Built-in constraints: `addition<T1,T2,R> subtraction multiplication division index<T1,T2,R> comparison<T>`. Custom:
`constraint Printable!<U> { fn Print(v U*); }` then `struct W!<T> where Printable<T> { }`.
`f fn!<i32, bool> = IsEven; f(5);`

## Casts, bitwise, intrinsics

`x as i16`: int<->int, float<->float, enum->i32. Pointer casts need `unsafe(PointerCast)`.
Bitwise (functions, ints of same type): `bitAnd bitOr bitXor bitNot bitShiftLeft bitShiftRight`. `len(&arr)`, `sizeof!<T>()`, `typeof!<T>()`, `default!<T>()` (needs `unsafe(Default)`).

## Unsafe

`unsafe(CallUnsafe, PointerCast, StructInternals, Default) { ... }` opts in per category. `StructInternals` bypasses field access rules.

## Context, allocators, panic

`context` (type `Context*`): `applicationName`, `applicationVersion`, `panicHandler`, `globalAllocator` (malloc/free default), `tempAllocator` (1 MB arena default). Override for a block: `using NewCtx { ... }`.
Allocator API (all take trailing `allocator Allocator = context.globalAllocator`):
`Alloc(size)`, `Alloc!<T>()`, `AllocArr!<T>(count)`, `Make!<T>(val)` (alloc + init, returns `T mut*`), `MakeArr!<T>(slice)`, `Free!<T>(ptr)`, `FreeArr!<T>(slice)`, `FreeAll()`. Custom: `Allocator!<S>(&state, fn!<AllocatorAction, S mut*, i32, i8*, i8* mut>)`; actions `.Alloc .Free .FreeAll`.
Panic handler: `PanicHandler!<S>(&state, fn!<S mut*, Exception*, void>, PanicStrategy::Abort|Exit)` (default Abort).

## Meta statements (compile time, `#` prefix)

`#line #filename #filepath #function`, `#log #info #warn #error "msg"`, `#if (cond) { } #else { }` (no new scope, cond compile-time), `#compileFlag("Name", default)` (default type i32/bool/string).

## Meta program (`Meta.raptor`, `module Main; using Meta;`)

Required entry points: `fn GetProject(flags CompileFlags*) Project*` (heap allocate with `Make!<Project>`), `fn Analyse(buildLogs BuildLog[+] mut*, flags CompileFlags*, ast TypedAst*)`, `fn OnSuccess(buildLogs BuildLog[], flags CompileFlags*)`, `fn OnFailure(...)`. `Project { name, version: ProjectVersion{major,minor,patch,description}, outputType: OutputType::Exe|Lib, debugSymbols, optimisationLevel: OptimisationLevel::None|Less|Default|Full, externUnsafe, files: List!<string>, libraries: List!<IncludedLibrary>, isMetaProgram, additionalCompileFlags: List!<AdditionalCompileFlag>, emitIiToFile }`. Stdlib: `IncludedLibrary { name: "Raptor", minimumVersion: MinProjectVersion(), maximumVersion: MaxProjectVersion(), source: LibrarySource::Raptor }`. See `TestProject/Meta.raptor` for a complete example; `StandardLibrary/Meta.raptor` for a library.

## Library surface (names only; grep the `.raptor` files for signatures)

- **Internals (always available)**: `string` (`CStr`, `Clone`, `ToLower`, `ToUpper`, `WrapCStr`, `Destroy`), `List`, `Maybe` (`Require`, `RequirePtr`, `HasValue`), `Result` (`Require`), allocators/arena, `Exception`/`PanicHandler`, `Context`, `Type`/`TypeKind` reflection, `HashCode(...)` for primitives, `Memcpy`, `Memset`.
- **Standard library `Raptor` (opt-in via meta program)**: `HashMap!<K,V>`, `HashSet!<T>`, `LinkedList!<T>` (each with `Add`, `Contains`, `GetIterator`/`Next` returning `Maybe`, and a `Free...`), `Min/Max/Abs` overloads, `Vec2/Vec3/Vec4`, `ToString(...)`. Hash collections need `HashCode<K>` + `comparison<K>`.
