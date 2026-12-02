using BenchmarkDotNet.Loggers;

public sealed class BDNLogger : ILogger
{
	public string Id => nameof(BDNLogger);
	public int Priority => 1000;

	public void Write(LogKind kind, string text)
	{
		if (kind is LogKind.Error or LogKind.Statistic)
			Console.Write(text);
	}

	public void WriteLine(LogKind kind, string text)
	{
		if (kind is LogKind.Error or LogKind.Statistic)
			Console.WriteLine(text);
	}

	public void WriteLine() { }
	public void Flush() { }
}
