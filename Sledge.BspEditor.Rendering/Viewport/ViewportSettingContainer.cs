using Sledge.Common.Shell.Settings;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using Sledge.Shell.Input;

namespace Sledge.BspEditor.Rendering.Viewport
{
	[Export(typeof(ISettingsContainer))]
	public class ViewportSettingContainer : ISettingsContainer
	{
		public string Name => "Sledge.BspEditor.Rendering.Viewport.ViewportSettingContainer";

		public bool ValuesLoaded { get; private set; } = false;

		[Setting("ForwardKey")] public EditorKeys ForwardKey = EditorKeys.W;
		[Setting("BackwardKey")] public EditorKeys BackwardKey = EditorKeys.S;
		[Setting("LeftMoveKey")] public EditorKeys LeftKey = EditorKeys.A;
		[Setting("RightMoveKey")] public EditorKeys RightKey = EditorKeys.D;
		[Setting("UpMoveKey")] public EditorKeys UpKey = EditorKeys.Q;
		[Setting("DownMoveKey")] public EditorKeys DownKey = EditorKeys.E;
		[Setting("PanRightKey")] public EditorKeys PanRightKey = EditorKeys.Right;
		[Setting("PanLeftKey")] public EditorKeys PanLeftKey = EditorKeys.Left;
		[Setting("TiltUpKey")] public EditorKeys TiltUpKey = EditorKeys.Up;
		[Setting("TiltDownKey")] public EditorKeys TiltDownKey = EditorKeys.Down;
		[Setting("FreeLookKey")] public EditorKeys FreeLookKey = EditorKeys.Z;

		public IEnumerable<SettingKey> GetKeys()
		{
			yield return new SettingKey("Controls", "ForwardKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "BackwardKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "LeftMoveKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "RightMoveKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "UpMoveKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "DownMoveKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "PanRightKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "PanLeftKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "TiltUpKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "TiltDownKey", typeof(EditorKeys));
			yield return new SettingKey("Controls", "FreeLookKey", typeof(EditorKeys));
		}

		public void LoadValues(ISettingsStore store)
		{
			store.LoadInstance(this);
			ValuesLoaded = true;
		}

		public void StoreValues(ISettingsStore store)
		{
			store.StoreInstance(this);
		}
	}

}
