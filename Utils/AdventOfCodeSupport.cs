using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;

public static partial class AdventOfCodeSupport
{
	public const int Year = 2026;
	private static string? _projectRoot;
	public static string ProjectRoot
	{
		get
		{
			var value = _projectRoot;
			if (value is { }) return value;
			return Fallback();

			static string Fallback()
			{
				var dir = AppContext.BaseDirectory;
				while (!File.Exists(Path.Combine(dir, $"AdventOfCode{Year}.slnx")))
				{
					dir = Path.GetDirectoryName(dir) ?? throw new Exception("Failed to find project root");
				}

				var value = Path.Combine(dir, "Info");
				Directory.CreateDirectory(value);
				_projectRoot = value;
				return value;
			}
		}
	}

	private static string? _lockFilePath;
	private static string LockFilePath
	{
		get
		{
			var value = _lockFilePath;
			if (value is { }) return value;
			return Fallback();

			static string Fallback()
			{
				var value = Path.Combine(ProjectRoot, "lock.txt");
				_lockFilePath = value;
				return value;
			}
		}
	}

	[MemberNotNullWhen(true, nameof(Cookie))]
	[MemberNotNullWhen(true, nameof(Client))]
	public static bool HasCookie => Cookie is { };
	private static string? _cookie;
	private static string? Cookie
	{
		get
		{
			var value = _cookie;
			if (value is { }) return value == "" ? null : value;
			return Fallback();

			static string? Fallback()
			{
				var path = Path.Combine(ProjectRoot, "cookie.txt");
				if (!File.Exists(path))
				{
					_cookie = "";
					return null;
				}
				var file = File.ReadAllText(path).Trim();
				var value = File.ReadAllText(file);
				_cookie = value;
				return value;
			}
		}
	}

	private static void RunWithLock(Action a)
	{
		SpinWait sw = new();
		FileStream? fs;
		int fails = 0;
		while (true)
		{
			var path = LockFilePath;
			fs = null;
			try
			{
				fs = File.Open(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
			}
			catch when (++fails < 1000)
			{
				fs?.Dispose();
				fs = null;
			}

			if (fs == null)
			{
				sw.SpinOnce();
				continue;
			}
			else
			{
				break;
			}
		}

		try
		{
			a();
		}
		finally
		{
			fs?.Dispose();
		}
	}

	private static T RunWithLock<T>(Func<T> f)
	{
		T result = default!;
		RunWithLock(void () => result = f());
		return result;
	}

	public static int[] GetSolvedParts(int day, int year = Year)
	{
		return RunWithLock(() =>
		{
			var path = Path.Combine(ProjectRoot, year.ToString(CultureInfo.InvariantCulture), day.ToString(CultureInfo.InvariantCulture), "solved.txt");
			if (!File.Exists(path)) return [];
			else return File.ReadAllText(path).Split(',').Select(int.Parse).ToArray();
		});
	}

	public static void AddSolvedPart(int part, int day, int year = Year)
	{
		RunWithLock(() =>
		{
			var path = Path.Combine(ProjectRoot, year.ToString(CultureInfo.InvariantCulture), day.ToString(CultureInfo.InvariantCulture), "solved.txt");
			var list = !File.Exists(path) ? [part] : File.ReadAllText(path).Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).Append(part).Distinct().ToArray();
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, string.Join(",", list.Select((x) => x.ToString(CultureInfo.InvariantCulture))));
		});
	}

	private static HttpClient? _client;
	private static HttpClient? Client
	{
		get
		{
			var value = _client;
			if (value is { }) return value;
			if (Cookie is null) return null;
			return Fallback();

			static HttpClient Fallback()
			{
				HttpClientHandler handler = new() { UseCookies = false, AutomaticDecompression = DecompressionMethods.All };
				HttpClient result = new(handler) { BaseAddress = new Uri("https://adventofcode.com/") };
				var comment = new ProductInfoHeaderValue("(Custom library by hamarb123.help@gmail.com - https://github.com/hamarb123/AdventOfCode2026)");
				result.DefaultRequestHeaders.UserAgent.Add(comment);
				result.DefaultRequestHeaders.Add("cookie", $"session={Cookie}");
				var old = Interlocked.CompareExchange(ref _client, result, null);
				return old ?? result;
			}
		}
	}

	private static long _lastAttemptToDownloadInput = long.MinValue;
	private static Lock _getInputLocker = new();

	public static string? GetInput(int day, int year = Year)
	{
		var path = Path.Combine(ProjectRoot, year.ToString(CultureInfo.InvariantCulture), day.ToString(CultureInfo.InvariantCulture), "input.txt");

		var result = RunWithLock(() =>
		{
			if (File.Exists(path)) return File.ReadAllText(path, Encoding.UTF8);
			else return null;
		});

		if (result == null)
		{
			if (!HasCookie) throw new InvalidOperationException($"Cannot download input file without cookie - place the file into {path}.");

			try
			{
				// Rate limit downloads:
				SpinWait sw = new();
				goto again;
				spin:
				sw.SpinOnce();
				again:
				lock (_getInputLocker)
				{
					if (_lastAttemptToDownloadInput > long.MinValue && Stopwatch.GetElapsedTime(_lastAttemptToDownloadInput).TotalSeconds < 1.0)
					{
						goto spin;
					}
					_lastAttemptToDownloadInput = Stopwatch.GetTimestamp();
				}

				var httpResult = Client.GetAsync(string.Create(CultureInfo.InvariantCulture, $"{year}/day/{day}/input")).GetAwaiter().GetResult();
				if (httpResult.IsSuccessStatusCode) result = httpResult.Content.ReadAsStringAsync().GetAwaiter().GetResult();
				httpResult?.Dispose();
			}
			catch
			{
				return null;
			}

			if (result != null)
			{
				RunWithLock(() =>
				{
					Directory.CreateDirectory(Path.GetDirectoryName(path)!);
					File.WriteAllText(path, result, Encoding.UTF8);
				});
			}
		}

		return result;
	}

	private static long _lastAttemptToSubmit = long.MinValue;
	private static Lock _submitLocker = new();

	public static void SubmitAnswer(string answer, int partNumber, int day, int year = Year)
	{
		if (!HasCookie) throw new InvalidOperationException($"Cannot submit answers without cookie.");

		// Rate limit submissions:
		SpinWait sw = new();
		goto again;
		spin:
		sw.SpinOnce();
		again:
		lock (_submitLocker)
		{
			if (_lastAttemptToSubmit > long.MinValue && Stopwatch.GetElapsedTime(_lastAttemptToSubmit).TotalSeconds < 1.0)
			{
				goto spin;
			}
			_lastAttemptToSubmit = Stopwatch.GetTimestamp();
		}

		var solved = GetSolvedParts(day, year);
		if (solved.Contains(partNumber)) return;
		Console.Write($"Submit part {partNumber} for day {day} (Y/N)? ");
		var key = Console.ReadKey().Key;
		Console.WriteLine();
		if (key != ConsoleKey.Y)
		{
			Console.Write($"Mark as finished (Y/N)? ");
			key = Console.ReadKey().Key;
			Console.WriteLine();
			if (key == ConsoleKey.Y) AddSolvedPart(partNumber, day, year);
			return;
		}
		HttpContent content = new StringContent(string.Create(CultureInfo.InvariantCulture, $"level={partNumber}&answer={Uri.EscapeDataString(answer)}"));
		content.Headers.Clear();
		content.Headers.Add("Content-Type", "application/x-www-form-urlencoded");
		string html;
		try
		{
			var result = Client.PostAsync(string.Create(CultureInfo.InvariantCulture, $"{year}/day/{day}/answer"), content).GetAwaiter().GetResult();
			if (!result.IsSuccessStatusCode) throw new Exception($"Submission failed: {result.ReasonPhrase}");
			html = result.Content.ReadAsStringAsync().GetAwaiter().GetResult();
			result?.Dispose();
		}
		catch (Exception ex)
		{
			Console.WriteLine($"Submission failed: {ex.Message}");
#if DEBUG
			Console.WriteLine($"Stack trace: {ex.StackTrace}");
#endif
			return;
		}

		if (RegexGoldStar().IsMatch(html))
		{
			Console.WriteLine($"Part {partNumber} solved successfully!");
			AddSolvedPart(partNumber, day, year);
		}
		else if (RegexIncorrect().IsMatch(html))
		{
			Console.WriteLine("Answer is wrong.");
		}
		else if (RegexTooHigh().IsMatch(html))
		{
			Console.WriteLine("Answer is too high.");
		}
		else if (RegexTooLow().IsMatch(html))
		{
			Console.WriteLine("Answer is too low.");
		}
		else
		{
			var match = RegexWaitBefore().Match(html);
			if (match.Success)
			{
				Console.WriteLine($"Please {match.Captures[0].Value} submitting again.");
			}
			else
			{
				Console.WriteLine("Unrecognised HTML response.");
#if DEBUG
				Console.WriteLine(html);
				Console.WriteLine();
#endif
			}
		}
	}

	public static (string Input, string Result)[] GetSamples(int part, int day, int year = Year)
	{
		return RunWithLock(() =>
		{
			var folder = Path.Combine(ProjectRoot, year.ToString(CultureInfo.InvariantCulture), day.ToString(CultureInfo.InvariantCulture));
			if (!Directory.Exists(folder)) return [];
			List<(string Input, string Result, int Index)> results = [];
			var exStart = string.Create(CultureInfo.InvariantCulture, $"sample_input_part_{part}");
			foreach (var file in Directory.EnumerateFiles(folder))
			{
				var name = Path.GetFileName(file);
				if (!name.StartsWith(exStart)) continue;
				if (!name.EndsWith(".txt")) continue;
				var trimmed = name.AsSpan()[exStart.Length..^4];
				int id = 0;
				if (trimmed.Length == 0)
				{
					id = 0;
				}
				else if (trimmed[0] == '_' && int.TryParse(trimmed[1..], CultureInfo.InvariantCulture, out var x) && x > 0)
				{
					id = x;
				}
				else
				{
					continue;
				}
				var contents = File.ReadAllText(file);
				if (contents == "") continue;
				var answerFile = Path.Combine(folder, id == 0 ? string.Create(CultureInfo.InvariantCulture, $"sample_result_part_{part}.txt") : string.Create(CultureInfo.InvariantCulture, $"sample_result_part_{part}_{id}.txt"));
				if (!File.Exists(answerFile)) continue;
				var answerContents = File.ReadAllText(answerFile);
				if (answerContents == "") continue;
				results.Add((contents, answerContents.Trim(), id));
			}
			return results.OrderBy((x) => x.Index).Select((x) => (x.Input, x.Result)).ToArray();
		});
	}

	// Copied from https://github.com/Zaneris/AdventOfCodeSupport/blob/main/AdventOfCodeSupport/AdventClient.cs

	[GeneratedRegex("gold star")]
	private static partial Regex RegexGoldStar();

	[GeneratedRegex("not the right answer")]
	private static partial Regex RegexIncorrect();

	[GeneratedRegex("answer is too low")]
	private static partial Regex RegexTooLow();

	[GeneratedRegex("answer is too high")]
	private static partial Regex RegexTooHigh();

	[GeneratedRegex("wait.+before")]
	private static partial Regex RegexWaitBefore();
}
