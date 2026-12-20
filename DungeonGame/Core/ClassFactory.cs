using System.Reflection;

namespace DungeonGame.Core;

/// <summary>
/// Creates every class derived from <typeparamref name="T"/> found in the given assemblies (the game's and the
/// mods'), so a new achievement or quest needs only its class: no list or registration code. A class has
/// exactly one public constructor; each of its parameters is filled with the service of that type from
/// <paramref name="services"/> (the list the game publishes for mods), in any number and order. A class that
/// cannot be loaded or created, or whose name is already taken (also by a class of another assembly), is
/// reported and skipped; the others still work.
/// </summary>
/// <param name="name">The unique name of a created object (an achievement's or quest's name).</param>
public sealed class ClassFactory<T>(IReadOnlyDictionary<Type, object> services, Func<T, string> name) where T : class
{
    /// <param name="report">Called with a reason for every class that is skipped.</param>
    /// <returns>The objects, ordered by name.</returns>
    public IReadOnlyList<T> CreateAll(IEnumerable<Assembly> assemblies, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        var created = new List<T>();
        foreach (var type in assemblies.SelectMany(assembly => TypesOf(assembly, report)).Where(IsCandidate))
        {
            if (Create(type, report) is not { } instance)
                continue;
            if (created.Any(other => name(other) == name(instance)))
            {
                report($"{type.FullName}: the name '{name(instance)}' is already taken.");
                continue;
            }
            created.Add(instance);
        }
        return created.OrderBy(name, StringComparer.Ordinal).ToList();
    }

    /// <summary>The types of <paramref name="assembly"/> in name order; those that cannot be loaded (e.g. a mod built against another version of the game) are reported.</summary>
    private static IEnumerable<Type> TypesOf(Assembly assembly, Action<string> report)
    {
        Type?[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            foreach (var problem in e.LoaderExceptions.OfType<Exception>().Select(error => error.Message).Distinct())
                report($"{assembly.GetName().Name}: a type cannot be loaded: {problem}");
            types = e.Types;
        }
        return types.OfType<Type>().OrderBy(type => type.FullName, StringComparer.Ordinal);
    }

    private static bool IsCandidate(Type type) =>
        type is { IsClass: true, IsAbstract: false } && type.IsSubclassOf(typeof(T));

    private T? Create(Type type, Action<string> report)
    {
        var constructors = type.GetConstructors();
        if (constructors.Length != 1)
        {
            report($"{type.FullName}: needs exactly one public constructor.");
            return null;
        }

        var parameters = constructors[0].GetParameters();
        var arguments = new object[parameters.Length];
        for (var i = 0; i < parameters.Length; i++)
        {
            if (!services.TryGetValue(parameters[i].ParameterType, out var service))
            {
                report($"{type.FullName}: no service of type {parameters[i].ParameterType.Name} for '{parameters[i].Name}'.");
                return null;
            }
            arguments[i] = service;
        }

        try
        {
            return (T)constructors[0].Invoke(arguments);
        }
        catch (TargetInvocationException e)
        {
            report($"{type.FullName}: its constructor failed: {e.InnerException?.Message}");
            return null;
        }
    }
}
