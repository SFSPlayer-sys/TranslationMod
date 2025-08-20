using HarmonyLib;
using SFS;
using SFS.Translations;
using SFS.World;
using UnityEngine;
using SFS.UI;
using SFS.Input;
using SFS.IO;
using SFS.Parsers.Json;
using System.Collections;
using System.Linq;
using TMPro;
using System.Collections.Generic;

namespace Translation
{
	[HarmonyPatch(typeof(BaseAssigner))]
	[HarmonyPatch("Awake")]
	public class BaseAssignerEarlyPatch
	{
		public static void Postfix()
		{
		  // 暂时移除快捷键监听
		}
	}
	[HarmonyPatch(typeof(GameManager))]
	[HarmonyPatch("Start")]
	public class StartupPatch
	{
		public static void Postfix()
		{
			// GlobalHotkeyInstaller.Ensure();
			SavedLanguageApplier.TryApplyAfterUIReady();

		}
	}
	// 仅在初始化引发的第一次下拉变更时，阻止将语言保存为 English
	[HarmonyPatch(typeof(LanguageSettings))]
	[HarmonyPatch("Initialize")]
	public class LanguageSettingsInitializeGuardPatch
	{
		public static void Prefix()
		{
			DropdownGuard.SkipNextChange = true;
			
		}
	}
	[HarmonyPatch(typeof(LanguageSettings))]
	[HarmonyPatch("LanguageDropdownChanged")]
	public class LanguageSettingsDropdownGuardPatch
	{
		public static bool Prefix(int index)
		{
			if (!DropdownGuard.SkipNextChange) return true;
			DropdownGuard.SkipNextChange = false;
			
			// 始终拦截初始化引发的第一次变更，避免误保存
			return false;
		}
	}
	static class DropdownGuard
	{
		public static bool SkipNextChange;
	}
	static class OnlineLanguageBlocker
	{
		public static bool allowNextDefaultSwitch;
	}

	// 禁止在线语言链接加载：直接标记初始化完成，不读取网络与缓存
	[HarmonyPatch(typeof(LanguageLoader))]
	[HarmonyPatch("DownloadLinks")]
	public class LanguageLoader_DisableOnlineLinksPatch
	{
		public static bool Prefix(LanguageLoader __instance)
		{
			try
			{
				var backing = AccessTools.Field(typeof(LanguageLoader), "<IsInitialized>k__BackingField");
				if (backing != null)
				{
					backing.SetValue(__instance, true);
				}
			}
			catch (System.Exception)
			{
			}
			// 不执行原方法
			return false;
		}
	}

	// 过滤可用语言：移除在线语言，仅保留 English 与本地自定义
	[HarmonyPatch(typeof(LanguageLoader))]
	[HarmonyPatch("GetAvailableLanguages")]
	public class LanguageLoader_FilterAvailableLanguagesPatch
	{
		public static void Postfix(ref LanguageLoader.LanguageReference[] __result)
		{
			if (__result == null) return;
			var filtered = __result.Where(l => l == null || l.custom || (l != null && l.name == "English")).ToArray();
			__result = filtered;
		}
	}

	// 禁止下载在线语言：直接回调失败，并允许这一次回退到 Default
	[HarmonyPatch(typeof(LanguageLoader))]
	[HarmonyPatch("DownloadLanguage")]
	public class LanguageLoader_BlockDownloadLanguagePatch
	{
		public static bool Prefix(string name, System.Action<bool, string> onLoaded)
		{
			OnlineLanguageBlocker.allowNextDefaultSwitch = true;
			onLoaded?.Invoke(false, null);
			return false;
		}
	}

	// 防护：阻止将 LanguageSettings_2 从非英文覆盖为英文（例如某些初始化流程意外触发）
	[HarmonyPatch(typeof(SFS.IO.FilePath))]
	[HarmonyPatch("WriteText")]
	public class LanguageSettingsFileWriteGuardPatch
	{
		public static bool Prefix(SFS.IO.FilePath __instance, ref string text)
		{
			try
			{
				string path = __instance.ToString();
				var settingsPath = FileLocations.GetSettingsPath("LanguageSettings_2").ToString();
				if (!string.Equals(path, settingsPath, System.StringComparison.OrdinalIgnoreCase)) return true;

				LanguageLoader.LanguageReference intended = null;
				try { intended = JsonWrapper.FromJson<LanguageLoader.LanguageReference>(text); } catch { }
				if (intended != null && intended.name == "English")
				{
					var currentPath = FileLocations.GetSettingsPath("LanguageSettings_2");
					if (currentPath.FileExists())
					{
						var currentJson = currentPath.ReadText();
						var current = JsonWrapper.FromJson<LanguageLoader.LanguageReference>(currentJson);
						if (current != null && !string.IsNullOrEmpty(current.name) && current.name != "English")
						{
							
							return false;
						}
					}
				}
			}
			catch (System.Exception)
			{
			}
			return true;
		}
	}
	static class SavedLanguageApplier
	{
		static bool applied;
		static bool earlyApplied;

		public static void TryApplyEarly()
		{
			if (earlyApplied) {  return; }
			Base.language.RunAfterInitialization(() =>
			{
				
				if (earlyApplied) {  return; }
				var saved = ReadSavedLanguage();
				if (saved == null) {  earlyApplied = true; return; }
				
				Base.language.LoadLanguage(saved, Menu.read, success => { earlyApplied = true;  });
			});
		}
		public static void TryApplyAfterUIReady()
		{
			if (applied) {  return; }
			Base.language.RunAfterInitialization(() =>
			{
				if (applied) {  return; }
				CoroutineRunnerHelper.Run(ApplyAfterOneFrame());
			});
		}
		static IEnumerator ApplyAfterOneFrame()
		{
			
			// 延后一帧
			yield return null;
			if (applied) yield break;
			var saved = ReadSavedLanguage();
			if (saved == null) {  applied = true; yield break; }
			var available = Base.language.GetAvailableLanguages();
			
			bool step2Done = false;
			
			Base.language.LoadLanguage(saved, Menu.read, success => {  step2Done = true; applied = true; });
			while (!step2Done) yield return null;
			

			// Soft-refresh Home screen to ensure static texts update without manual screen switching
			UIRefreshHelper.TryRefreshHomeScreen();
		}
		public static LanguageLoader.LanguageReference ReadSavedLanguage()
		{
			try
			{
				var path = FileLocations.GetSettingsPath("LanguageSettings_2");
				
				if (!path.FileExists()) return null;
				var json = path.ReadText();
				var saved = JsonWrapper.FromJson<LanguageLoader.LanguageReference>(json);
				
				return saved;
			}
			catch (System.Exception) {  return null; }
		}
		static void PersistSavedLanguage(LanguageLoader.LanguageReference language)
		{
			try
			{
				var path = FileLocations.GetSettingsPath("LanguageSettings_2");
				var record = new LanguageLoader.LanguageReference { name = language.name, custom = language.custom };
				string json = JsonWrapper.ToJson(record, true);
				path.WriteText(json);
				
			}
			catch (System.Exception)
			{
			}
		}
	}
	static class CoroutineRunnerHelper
	{
		static GameObject host;
		static InternalRunner runner;
		public static void Run(IEnumerator routine)
		{
			if (runner == null)
			{
				host = new GameObject("TranslationCoroutineRunner");
				runner = host.AddComponent<InternalRunner>();
				Object.DontDestroyOnLoad(host);
			}
			runner.StartCoroutine(routine);
		}

		class InternalRunner : MonoBehaviour { }
	}
	// Example 显示为 English
	[HarmonyPatch(typeof(LanguageLoader))]
	[HarmonyPatch("GetDisplayName")]
	public class ExampleAsEnglishDisplayPatch
	{
		public static void Postfix(ref string __result, LanguageLoader.LanguageReference a)
		{
			if (a != null && a.name == "Example")
			{
				__result = "English";
			}
		}
	}
	[HarmonyPatch(typeof(Loc))]
	[HarmonyPatch("SetLanguage")]
	public class LocSetLanguageForceApplyPatch
	{
		public static bool Prefix(ref string newLanguageName, SFS_Translation language)
		{
			
			// 若保存的是非英文，而有人试图切回 Default（英文），则拦截；
			// 但如果是我们刚刚拦了在线下载，允许这一次回退（避免死循环），并清标志
			var saved = SavedLanguageApplier.ReadSavedLanguage();
			if (saved != null && !string.IsNullOrEmpty(saved.name) && saved.name != "English" && newLanguageName == "Default")
			{
				if (OnlineLanguageBlocker.allowNextDefaultSwitch)
				{
					OnlineLanguageBlocker.allowNextDefaultSwitch = false;
					
				}
				else
				{
					
					return false;
				}
			}
			// 保留刷新修复：当名称相同但对象不同，强制执行原方法
			if (newLanguageName == Loc.languageName && !object.ReferenceEquals(language, Loc.main))
			{
				Loc.languageName = null;
			}
			return true;
		}

		public static void Postfix(string newLanguageName, SFS_Translation language)
		{
			
		}
	}
	public class HotkeyListener : MonoBehaviour
	{
		public static HotkeyListener main;
		void Awake()
		{
			main = this;
		}
		void OnDestroy()
		{
			if (main == this) main = null;
		}
		void Update()
		{
			if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.T))
			{
				
				OpenLanguageMenu();
			}
		}
		void OpenLanguageMenu()
		{
			if (LanguageSettings.main != null)
			{
				
				LanguageSettings.main.Initialize(() => { });
				LanguageSettings.main.OpenLanguageSelector();
			}
			else
			{
				
			}
		}
	}
	static class UIRefreshHelper
	{
		public static void TryRefreshHomeScreen()
		{
			try
			{
				if (ScreenManager.main == null || ScreenManager.main.CurrentScreen == null) return;
				var current = ScreenManager.main.CurrentScreen;
				if (current is HomeManager)
				{
					
					current.OnClose();
					current.OnOpen();
				}
			}
			catch (System.Exception)
			{
			}
		}
	}
	// 让通过 ButtonBuilder 创建的按钮文本在语言切换时自动刷新
	[HarmonyPatch(typeof(ButtonBuilder))]
	[HarmonyPatch("OnCreated")]
	public class ButtonBuilderOnCreatedRefreshPatch
	{
		public static void Postfix(object __instance, NewElement element)
		{
			try
			{
				var field = AccessTools.Field(typeof(ButtonBuilder), "text");
				var getter = field?.GetValue(__instance) as System.Func<string>;
				if (getter == null) return;
				var adapter = element.GetComponentInChildren<TextAdapter>();
				if (adapter == null) return;
				var refresher = element.gameObject.GetComponent<ButtonTextRefresher>();
				if (refresher == null) refresher = element.gameObject.AddComponent<ButtonTextRefresher>();
				refresher.Bind(adapter, getter);
				
			}
			catch (System.Exception)
			{
			}
		}
	}
	public class ButtonTextRefresher : MonoBehaviour
	{
		TextAdapter adapter;
		System.Func<string> getter;
		public void Bind(TextAdapter adapter, System.Func<string> getter)
		{
			this.adapter = adapter;
			this.getter = getter;
			UpdateText();
		}
		void OnEnable()
		{
			Loc.OnChange += UpdateText;
		}
		void OnDisable()
		{
			Loc.OnChange -= UpdateText;
		}
		void UpdateText()
		{
			try
			{
				if (adapter != null && getter != null)
				{
					adapter.Text = getter();
				}
			}
			catch (System.Exception)
			{
			}
		}
	}
	// 禁用“Your custom translation is out of date”报告
	[HarmonyPatch(typeof(LanguageLoader))]
	[HarmonyPatch("ShowDeserializationReport")]
	public class LanguageLoader_SkipDeserializationReportPatch
	{
		public static bool Prefix(List<FieldReference> missing, List<FieldReference> unused, System.Action callback)
		{
			try { callback?.Invoke(); } catch {}
			return false; 
		}
	}
}