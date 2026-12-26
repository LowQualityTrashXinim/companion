using Godot;

namespace CompanionApp.Common.Utilities;

/// <summary>
/// Reads and writes simple values in a text file.
/// Missing or unreadable values fall back to a default, so a damaged file never stops the app.
/// </summary>
public sealed class SettingsFile
{
	private readonly string _path;
	private readonly ConfigFile _values = new();

	/// <param name="path">For example "user://settings.cfg", which is in the user's own data folder.</param>
	public SettingsFile(string path)
	{
		_path = path;

		if (FileAccess.FileExists(path) && _values.Load(path) != Error.Ok)
		{
			GD.PushWarning($"Could not read {path}. Using default settings.");
			_values.Clear();
		}
	}

	public bool Has(string section, string key)
	{
		return _values.HasSectionKey(section, key);
	}

	public T Get<[MustBeVariant] T>(string section, string key, T defaultValue)
	{
		Variant fallback = Variant.From(defaultValue);
		Variant value = _values.GetValue(section, key, fallback);

		return value.VariantType == fallback.VariantType ? value.As<T>() : defaultValue;
	}

	public void Set<[MustBeVariant] T>(string section, string key, T value)
	{
		_values.SetValue(section, key, Variant.From(value));
	}

	public void Save()
	{
		Error result = _values.Save(_path);

		if (result != Error.Ok)
		{
			GD.PushWarning($"Could not save {_path}: {result}");
		}
	}
}
