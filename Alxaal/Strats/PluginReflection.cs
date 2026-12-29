// Copied from XIVA by Tools/sync_from_xiva.py: change it there.
using ECommons.DalamudServices;

namespace Alxaal.Strats;

// Reads and changes other plugins' live objects by name. What a plugin no longer has throws.
internal static class PluginReflection
{
	public const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
		| BindingFlags.DeclaredOnly;

	public static bool IsLoaded(string name)
	{
		foreach (var plugin in Svc.PluginInterface.InstalledPlugins)
		{
			if (plugin.IsLoaded && plugin.InternalName == name)
				return true;
		}

		return false;
	}

	// A field or property by name, from the object's own type up. Throws when Splatoon no longer has it.
	public static MemberInfo Member(Type type, string name)
	{
		for (var t = type; t != null; t = t.BaseType)
		{
			if (t.GetField(name, All) is { } field)
				return field;

			if (t.GetProperty(name, All) is { } property)
				return property;
		}

		throw new MissingMemberException(type.Name, name);
	}

	public static object? Read(Type type, object? target, string name) =>
		Member(type, name) is FieldInfo field ? field.GetValue(target) : ((PropertyInfo)Member(type, name)).GetValue(target);

	public static object? Get(object target, string name) => Read(target.GetType(), target, name);

	public static T Get<T>(object target, string name) => (T)(Get(target, name) ?? throw new MissingMemberException(target.GetType().Name, name));

	public static void Set(object target, string name, object? value)
	{
		if (Member(target.GetType(), name) is FieldInfo field)
			field.SetValue(target, value);
		else
			((PropertyInfo)Member(target.GetType(), name)).SetValue(target, value);
	}

	public static MethodInfo Method(Type type, string name, int parameters)
	{
		for (var t = type; t != null; t = t.BaseType)
		{
			foreach (var method in t.GetMethods(All))
			{
				if (method.Name == name && method.GetParameters().Length == parameters)
					return method;
			}
		}

		throw new MissingMethodException(type.Name, name);
	}

	public static object? Call(object target, string name, params object?[] arguments) =>
		Method(target.GetType(), name, arguments.Length).Invoke(target, arguments);
}
