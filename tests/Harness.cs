using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

[AttributeUsage(AttributeTargets.Method)]
public class Covers : Attribute { public string Ids; public Covers(string ids) { Ids = ids; } }

public class Failed : Exception { public Failed(string m) : base(m) { } }

public static class Check
{
    public static void Is(object expected, object actual, string why)
    { if (!object.Equals(expected, actual)) throw new Failed(why + ": expected " + (expected ?? "null") + ", got " + (actual ?? "null")); }
    public static void True(bool ok, string why) { if (!ok) throw new Failed(why); }
    public static void Near(double expected, double actual, double slack, string why)
    { if (Math.Abs(expected - actual) > slack) throw new Failed(why + ": expected about " + expected + ", got " + actual); }
}

public static class Program
{
    // Usage: tests.exe [name filter]   or   tests.exe --matrix  (prints the traceability rows)
    public static int Main(string[] args)
    {
        var all = Assembly.GetExecutingAssembly().GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(m => m.GetCustomAttribute<Covers>() != null).OrderBy(m => m.DeclaringType.Name).ToList();
        if (args.Length > 0 && args[0] == "--matrix")
        {
            foreach (var m in all) foreach (var id in m.GetCustomAttribute<Covers>().Ids.Split(' '))
                Console.WriteLine(id + "|" + m.DeclaringType.Name + "|" + m.Name);
            return 0;
        }
        int bad = 0, ran = 0;
        foreach (var m in all)
        {
            if (args.Length > 0 && (m.DeclaringType.Name + "." + m.Name).IndexOf(args[0], StringComparison.OrdinalIgnoreCase) < 0) continue;
            ran++;
            try { m.Invoke(null, null); }
            catch (TargetInvocationException e)
            {
                bad++;
                Console.WriteLine("FAIL " + m.DeclaringType.Name + "." + m.Name + "\n     " +
                    (e.InnerException is Failed ? e.InnerException.Message : e.InnerException.ToString()));
            }
        }
        Console.WriteLine((ran - bad) + "/" + ran + " passed");
        return bad == 0 && ran > 0 ? 0 : 1;
    }
}
