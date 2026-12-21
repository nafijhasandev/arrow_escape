using System;
using UnityEngine;
using static CampaignPalette;
using static CampaignWidgets;

internal static class CampaignHome
{
    internal static RectTransform Build(Transform parent, CampaignWidgets ui, Action play)
    {
        RectTransform mark = ui.Box(parent, "Arrow Escape mark", 318f, 68f, 84f, 84f, Wall);
        ui.Bar(mark, 40f, 47f, 47f, 7f, 45f, White);
        ui.Bar(mark, 45f, 29f, 27f, 7f, 0f, White);
        ui.Bar(mark, 56f, 40f, 27f, 7f, 90f, White);
        ui.Label(parent, "Game title", "Arrow Escape", 96f, Wall, 32f, 159f, 656f, 114f);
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
