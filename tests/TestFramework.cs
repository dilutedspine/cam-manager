using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

// Minimal dependency-free test runner (no NuGet/SDK available; compiled with csc.exe C# 5).
// Any public method marked [Test] on a class marked [TestFixture] is run. A test fails if it throws.
// Usage: CamMgr.Tests.exe [filter]   (filter = substring of "Fixture.Method", case-insensitive)
namespace CamMgr.Tests
{
    [AttributeUsage(AttributeTargets.Class)]
    public class TestFixtureAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class TestAttribute : Attribute { }

    public class AssertionException : Exception
    {
        public AssertionException(string message) : base(message) { }
    }

    public static class Assert
    {
        public static void AreEqual<T>(T expected, T actual, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                Fail(string.Format("Expected <{0}> but was <{1}>.", Show(expected), Show(actual)), message);
            }
        }

        public static void IsTrue(bool condition, string message = null)
        {
            if (!condition) Fail("Expected true but was false.", message);
        }

        public static void IsFalse(bool condition, string message = null)
        {
            if (condition) Fail("Expected false but was true.", message);
        }

        public static void IsNull(object value, string message = null)
        {
            if (value != null) Fail(string.Format("Expected null but was <{0}>.", value), message);
        }

        public static void AreSame(object expected, object actual, string message = null)
        {
            if (!ReferenceEquals(expected, actual))
            {
                Fail(string.Format("Expected same instance <{0}> but was <{1}>.", Show(expected), Show(actual)), message);
            }
        }

        private static string Show(object o)
        {
            if (o == null) return "null";
            if (o is string) return "\"" + o + "\"";
            return o.ToString();
        }

        private static void Fail(string detail, string message)
        {
            throw new AssertionException(string.IsNullOrEmpty(message) ? detail : message + " " + detail);
        }
    }

    public static class TestRunner
    {
        public static int Main(string[] args)
        {
            string filter = args.Length > 0 ? args[0] : null;
            int passed = 0;
            var failures = new List<string>();

            var fixtures = typeof(TestRunner).Assembly.GetTypes()
                .Where(t => t.GetCustomAttributes(typeof(TestFixtureAttribute), false).Length > 0)
                .OrderBy(t => t.Name);

            foreach (Type fixture in fixtures)
            {
                var tests = fixture.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => m.GetCustomAttributes(typeof(TestAttribute), false).Length > 0)
                    .OrderBy(m => m.Name);

                foreach (MethodInfo test in tests)
                {
                    string name = fixture.Name + "." + test.Name;
                    if (filter != null && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;

                    object instance = Activator.CreateInstance(fixture);
                    try
                    {
                        test.Invoke(instance, null);
                        passed++;
                        Console.WriteLine("  PASS  " + name);
                    }
                    catch (TargetInvocationException ex)
                    {
                        Exception inner = ex.InnerException ?? ex;
                        string detail = inner is AssertionException ? inner.Message : inner.ToString();
                        failures.Add(name + ": " + detail);
                        Console.WriteLine("  FAIL  " + name + "\n        " + detail);
                    }
                    finally
                    {
                        IDisposable d = instance as IDisposable;
                        if (d != null) d.Dispose();
                    }
                }
            }

            Console.WriteLine();
            Console.WriteLine(string.Format("{0} passed, {1} failed.", passed, failures.Count));
            if (passed + failures.Count == 0)
            {
                Console.WriteLine("No tests matched.");
                return 1;
            }
            return failures.Count == 0 ? 0 : 1;
        }
    }
}
