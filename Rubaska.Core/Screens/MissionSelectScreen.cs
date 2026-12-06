using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Rubaska.Core.Config;
using Rubaska.Core.Localization;

namespace Rubaska.Screens;

/// <summary>
/// Lists the missions loaded from Config/missions/. Selecting a mission
/// starts the game with the previously chosen character.
/// </summary>
class MissionSelectScreen : MenuScreen
{
    private readonly string characterType;
    private readonly List<string> missionIds;

    public MissionSelectScreen(string characterType)
        : base(Resources.SelectMission)
    {
        this.characterType = characterType;

        missionIds = GameConfig.Missions
            .OrderBy(pair => pair.Value.Name)
            .Select(pair => pair.Key)
            .ToList();

        foreach (string id in missionIds)
        {
            MissionConfig mission = GameConfig.GetMission(id);

            MenuEntry entry = new MenuEntry(string.IsNullOrEmpty(mission.Name) ? id : mission.Name);
            entry.Selected += MissionSelected;
            MenuEntries.Add(entry);
        }
    }

    private void MissionSelected(object sender, PlayerIndexEventArgs e)
    {
        string missionId = missionIds[MenuEntries.IndexOf((MenuEntry)sender)];

        MessageBoxScreen toast = new MessageBoxScreen(Resources.LetsGo, false, new TimeSpan(0, 0, 1), true);
        toast.Accepted += (s, args) =>
            LoadingScreen.Load(ScreenManager, true, e.PlayerIndex, new GameplayScreen(characterType, missionId));
        ScreenManager.AddScreen(toast, e.PlayerIndex);
    }

    public override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);

        MissionConfig mission = GameConfig.GetMission(missionIds[SelectedEntry]);
        if (!string.IsNullOrEmpty(mission.Description))
            DrawEntryDetails(new[] { mission.Description });
    }
}
