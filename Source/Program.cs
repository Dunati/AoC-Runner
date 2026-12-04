using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Configuration;
using System.Threading.Tasks;


public static class Runner
{
    private static readonly string CookiePath = ConfigurationManager.AppSettings["CookieFile"];
    private static readonly int AoC_Year = int.Parse(ConfigurationManager.AppSettings["Year"]);


    static IEnumerable<Type> DayTypes()
    {
        return Assembly.GetExecutingAssembly().GetTypes()
            .Where(x => typeof(BaseDay).IsAssignableFrom(x) && !x.IsAbstract && x.Namespace != null)
            .OrderBy(x => x.Namespace, StringComparer.Ordinal);
    }

    private static async Task RunAllDays()
    {
        foreach (Type t in DayTypes())
        {
            await Run(t, 0);
        }
    }

    static bool IsDayOpen(int day, int year)
    {
        var now = DateTime.UtcNow.AddHours(-5);
        if (now.Year > year || (now.Month == 12 && now.Day >= day))
        {
            return true;
        }

        var open = new DateTime(year, 12, day);

        var remaining = (open - now);
        Trace.Write($"The next puzzle opens in {remaining.Days*24+remaining.Hours}:{remaining.Minutes}:{remaining.Seconds:00} ");
        return false;
    }

    static async Task<bool> GetInput(int day, int year, string filename)
    {
        if (!IsDayOpen(day, year))
        {
            Trace.WriteLine("hold yer horses");
            return false;
        }

        if (File.Exists(filename))
        {
            return true;
        }

        try
        {
            string cookie = File.ReadAllText(CookiePath).Trim();
            var uri = new Uri("https://adventofcode.com");
            var cookies = new CookieContainer();
            cookies.Add(uri, new System.Net.Cookie("session", cookie));
            using var handler = new HttpClientHandler() { CookieContainer = cookies };
            using var client = new HttpClient(handler) { BaseAddress = uri };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("AoC-Runner/1.0 (+https://github.com/Dunati/AoC-Runner)");
            using var response = await client.GetAsync($"/{year}/day/{day}/input");
            response.EnsureSuccessStatusCode();
            byte[] input = await response.Content.ReadAsByteArrayAsync();

            await File.WriteAllBytesAsync(filename, input);
            return true;
        }
        catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException || e is CookieException)
        {
            string hint = (e as HttpRequestException)?.StatusCode switch
            {
                HttpStatusCode.BadRequest or HttpStatusCode.InternalServerError => $" (the session token in {CookiePath} is probably invalid or expired)",
                HttpStatusCode.NotFound => " (the puzzle does not exist or has not been released)",
                _ => "",
            };
            Trace.WriteLine($"\nFailed to download the input for {year} day {day}: {e.Message}{hint}");
            return false;
        }
    }

    public static bool CheckCookie()
    {
        if (!File.Exists(CookiePath))
        {
            Trace.WriteLine(@$"
To download inputs you need to copy your AoC cookie to {CookiePath}:

1. Log in to Advent of Code 
2. Right click the page and click ""inspect""
3. Navigate to the ""Network"" tab
4. Click repoad
5. Click on any request, and go to the ""Headers"" tab
6. Search through the ""Request Headers"" for a header named cookie.
7. You should find one value named Cookie that starts with ""session="", followed by a long string of hexadecimal characters. Copy the hex part of the value (without ""session="") and save it to {CookiePath}

");
            return false;
        }
        return true;
    }

    static int? Git(string arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("git", arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    public static bool CheckGitCrypt()
    {
        if (string.Equals(ConfigurationManager.AppSettings["RequireGitCrypt"], "false", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (Git("rev-parse --is-inside-work-tree") != 0)
        {
            return true;
        }

        if (Git("config --get filter.git-crypt.clean") == 0)
        {
            return true;
        }

        Trace.WriteLine(@"
Puzzle inputs are encrypted with git-crypt, but git-crypt is not set up in this clone.
Until it is, inputs would be committed in plaintext, and inputs already in the repository are unreadable.

If this repository has no key yet:
    git-crypt init
    git-crypt export-key <path outside the repository>    (keep this safe, it cannot be recovered)

If you already have a key for this repository:
    git-crypt unlock <path to key file>

To run without git-crypt, set RequireGitCrypt to false in App.config.
");
        return false;
    }

    public static async Task Main(string[] args)
    {
        if (!Debugger.IsAttached)
        {
            Trace.Listeners.Add(new ConsoleTraceListener());
            Trace.AutoFlush = true;
        }
        Type type;
        int day = 0;
        int part = 0;
        bool newDay = false;

        if (!CheckCookie() || !CheckGitCrypt())
        {
            return;
        }

        if (args.Length > 0)
        {
            if (args[0] == "all")
            {
                await RunAllDays();
                return;
            }
            else if (args[0] == "NewDay")
            {
                newDay = true;
            }
            else
            {
                if (!int.TryParse(args[0], out day))
                {
                    Trace.WriteLine($"Cannot parse {args[0]} as a day number");
                    return;
                }
            }
            if (args.Length > 1 && !int.TryParse(args[1], out part))
            {
                Trace.WriteLine($"Cannot parse {args[1]} as a part number");
                return;
            }

            if (part < 0 || part > 2)
            {
                Trace.WriteLine($"part {part} is not a valid part number");
                return;
            }
        }
        if (day == 0)
        {
            type = DayTypes().LastOrDefault();
            if (type == null)
            {
                Trace.WriteLine("No days created, automatically generating a new day for you");
                newDay = true;
            }
        }
        else
        {
            type = DayTypes().FirstOrDefault(x => x.Namespace == $"Day{day:00}");
            if (type == null)
            {
                Trace.WriteLine($"Cannot find a solution for day {day} specified on the command line");
                return;
            }
        }

        if (newDay)
        {
            day = type == null ? 1 : int.Parse(type.Namespace[3..]) + 1;
            Directory.CreateDirectory($"{DayPath(day)}");
            string template = File.ReadAllText($"{DayPath(0)}/Day.cs");
            using var stream = new StreamWriter($"{DayPath(day)}/Day.cs");
            stream.WriteLine($"namespace Day{day:00};");
            stream.WriteLine();
            stream.WriteLine(template);

            CopyFiles(day);

            await GetInput(day, AoC_Year, $"{DayPath(day)}/input1.txt");
        }
        else
        {
            await Run(type, part);
        }
    }

    static void CopyFiles(int day)
    {
        foreach (string file in Directory.GetFiles(DayPath(0), "*.yaml"))
        {
            File.Copy(file, Path.Combine(DayPath(day), Path.GetFileName(file)));
        }
    }

    static string DayPath(int day)
    {
        return $"Source/Days/Day{day:00}";
    }

    static async Task Run(Type type, int part)
    {
        BaseDay day = (BaseDay)Activator.CreateInstance(type);
        

        int number = day.Number;

        if (!await GetInput(number, AoC_Year, $"{DayPath(number)}/input1.txt"))
        {
            return;
        }

        if (part != 0)
        {
            RunPart(day, part);
        }
        else
        {
            if (day.Part == 0)
            {
                var _ = RunPart(day, 1) && RunPart(day, 2);
            }
            else
            {
                RunPart(day, day.Part);
            }
        }
    }


    static bool RunPart(BaseDay day, int part)
    {
        Trace.Write($"Running {day.Name}-{part} ");
        if (day.RunTests(part))
        {
            day.InTest = false;
            Trace.WriteLine($"  result: {day.Run(part)}\n");
            return true;
        }
        return false;
    }


}