using System;
using Godot;

namespace ComicChess.KnowledgeDemon;

/// <summary>
/// 让本 mod 主题里自带的 kreon FontVariation 复用游戏本体的同名资源。
/// 本 mod 历史上把原版 kreon 字体复制了一份（fonts/*.ttf），字体替换类 mod（如铁画银钩）只认
/// <c>res://themes/kreon_*_shared.tres</c> 这几个固定路径，改不到这份副本，于是本 mod 的中文会退回原版 Kreon。
/// 这里只把 base_font 重绑到宿主实体对象上：宿主之后往该对象注入的 CJK fallback 会自动生效，
/// 而字距等变体参数仍由本 mod 外层的 FontVariation 提供。
/// </summary>
internal static class KnowledgeDemonFontCompat
{
	private static readonly (string Local, string Host)[] Bindings =
	[
		("res://KnowledgeDemon/themes/kreon_regular_shared.tres", "res://themes/kreon_regular_shared.tres"),
		("res://KnowledgeDemon/themes/kreon_bold_shared.tres", "res://themes/kreon_bold_shared.tres"),
	];

	public static void Apply()
	{
		foreach ((string localPath, string hostPath) in Bindings)
		{
			try
			{
				if (!ResourceLoader.Exists(localPath) || !ResourceLoader.Exists(hostPath))
				{
					continue;
				}

				if (ResourceLoader.Load(localPath) is not FontVariation local)
				{
					continue;
				}

				if (ResourceLoader.Load(hostPath) is not Font host)
				{
					continue;
				}

				if (ReferenceEquals(local.BaseFont, host))
				{
					continue;
				}

				local.BaseFont = host;
				Entry.Logger.Info(
					$"[KnowledgeDemon] Bound {localPath} base font to host {hostPath} so locale font replacements stay visible.");
			}
			catch (Exception ex)
			{
				Entry.Logger.Warn($"[KnowledgeDemon] Could not bind host font for {localPath}: {ex.Message}");
			}
		}
	}
}
