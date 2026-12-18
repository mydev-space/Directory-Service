using Xunit;

// На этой машине IanaTimeZone.Create использует внутренний шов ResolveTimeZone,
// который временно подменяется в DomainFactory.
// Параллельный запуск тестов из разных классов сломал бы изоляцию.
// Все 236+ тестов выполняются за <100 мс, поэтому отключение параллелизма
// не влияет на скорость сборки.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
