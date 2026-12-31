#line hidden
#nullable enable

internal static class ObjectDumpExtensions
{
    extension<T>(T value)
    {
        /// <summary>
        ///     Prints the object with the values of its members.
        /// </summary>
        /// <param name="memberPaths">The paths from the object to the values, for example <c>WallType.Name</c>. Without a path, the output is a table with the first members.</param>
        /// <returns>The object.</returns>
        internal T Dump(params string[] memberPaths)
        {
            var loadContext = (global::System.IServiceProvider)global::System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(ObjectDumpExtensions).Assembly)!;
            var print = (global::System.Action<object?, string[]>)loadContext.GetService(typeof(global::System.Action<object?, string[]>))!;
            print.Invoke(value, memberPaths);

            return value;
        }
    }
}
