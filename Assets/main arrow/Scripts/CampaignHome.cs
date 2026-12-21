using System;
using UnityEngine;
using UnityEngine.UI;
using static CampaignPalette;
using static CampaignWidgets;

internal static class CampaignHome
{
    internal const string Title = "Arrow Escape";

    internal static RectTransform Build(Transform parent, CampaignWidgets ui, Texture2D icon, Action play)
    {
        RectTransform mark = ui.Box(parent, "Arrow Escape icon", 308f, 57f, 104f, 104f, Wall);
        if (icon != null)
        {
            mark.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RectTransform art = Node("Launcher artwork", mark);
            Stretch(art);
            var image = art.gameObject.AddComponent<RawImage>();
            image.texture = icon;
            image.raycastTarget = false;
        }
        else
        {
            ui.Bar(mark, 48f, 56f, 52f, 8f, 45f, White);
            ui.Bar(mark, 53f, 34f, 30f, 8f, 0f, White);
            ui.Bar(mark, 65f, 46f, 30f, 8f, 90f, White);
        }

        ui.Label(parent, "Game title", Title, 83f, Wall, 32f, 159f, 656f, 114f);
        ui.Label(parent, "How to play", "Read the turns. Find a clear exit.", 28f, Moss,
            36f, 269f, 648f, 47f, false);

        ui.Box(parent, "Preview shadow", 32f, 362f, 656f, 362f, CampaignPalette.Grid);
        RectTransform illustration = ui.Box(parent, "Puzzle preview", 32f, 346f, 656f, 362f, Wall);
        RectTransform surface = ui.Box(illustration, "Preview surface", 8f, 8f, 640f, 346f, White);
        RectTransform artwork = Node("Preview arrows", surface);
        Stretch(artwork);
        var board = artwork.gameObject.AddComponent<ArrowBoard>();
        board.raycastTarget = false;
        board.IsPreview = true;
        board.SetGridVisible(true);
        board.Load(ArrowCampaign.CreatePreview(), showImmediately: true);

        RectTransform controls = Node("Play controls", parent);
        Stretch(controls);
        ui.Box(controls, "Play button shadow", 208f, 785f, 304f, 77f, CampaignPalette.Grid);
        ui.Button(controls, "Enter lobby", "Play", 208f, 775f, 304f, 77f, Wall, White, play, out _);
        ui.Label(controls, "Campaign length", $"{ArrowCampaign.LevelCount} puzzles  /  {ArrowCampaign.LevelCount / ArrowCampaign.ChapterSize} chapters",
            23f, Moss, 58f, 868f, 604f, 41f, false);
        return controls;
    }
}
