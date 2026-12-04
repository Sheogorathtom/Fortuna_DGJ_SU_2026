using System.Runtime.CompilerServices;

// Тесты могут готовить состояние напрямую (спавн юнитов, трата маны),
// не открывая эти мутации остальному коду: всё остальное меняет игру только командами.
[assembly: InternalsVisibleTo("Fortuna.Core.Tests")]
