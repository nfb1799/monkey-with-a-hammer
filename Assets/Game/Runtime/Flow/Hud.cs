using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace MonkeyHammer
{
    /// <summary>All screens: title, scout caption, play, pause and result. Only listens and reports clicks; never changes the game.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        public enum Screen { Title, Scout, Play, Pause, Result }

        // Long enough that a player still hammering away doesn't skip the result.
        const long ButtonDelay = 900;

        public event Action ResumeClicked, RestartClicked, SoundClicked;

        VisualElement hearts, bolts, forestFill, loseMark, twoMark, threeMark, hqBar, hqFill, starRow;
        Label forest, best, goal, hint, resultTitle, resultForest, resultDetails;
        Button sound, resume, again;
        VisualElement[] screens;
        float shownForest;
        string shownHint;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            hearts = root.Q("hearts"); bolts = root.Q("bolts"); forestFill = root.Q("forest-fill");
            loseMark = root.Q("lose-mark"); twoMark = root.Q("two-mark"); threeMark = root.Q("three-mark");
            hqBar = root.Q("hq-bar"); hqFill = root.Q("hq-fill"); starRow = root.Q("stars");
            forest = root.Q<Label>("forest"); best = root.Q<Label>("best"); goal = root.Q<Label>("goal"); hint = root.Q<Label>("hint");
            resultTitle = root.Q<Label>("result-title"); resultForest = root.Q<Label>("result-forest"); resultDetails = root.Q<Label>("result-details");
            sound = root.Q<Button>("sound"); resume = root.Q<Button>("resume"); again = root.Q<Button>("again");
            screens = new[] { root.Q("title"), root.Q("scout"), root.Q("play"), root.Q("pause"), root.Q("result") };
            BuildLogo(root.Q("logo"));

            resume.clicked += () => Press(ResumeClicked);
            again.clicked += () => Press(RestartClicked);
            root.Q<Button>("restart").clicked += () => Press(RestartClicked);
            sound.clicked += () => Press(SoundClicked);

            GameEvents.LevelStarted += OnStarted;
            GameEvents.ForestChanged += SetForest;
            GameEvents.PlayerHit += SetHealth;
        }

        void OnDisable()
        {
            GameEvents.LevelStarted -= OnStarted;
            GameEvents.ForestChanged -= SetForest;
            GameEvents.PlayerHit -= SetHealth;
        }

        static void Press(Action action)
        {
            GameEvents.Raise(Cue.Click, Vector3.zero);
            action?.Invoke();
        }

        // The name as painted letter blocks, each a little crooked.
        static void BuildLogo(VisualElement logo)
        {
            int n = 0;
            foreach (string line in new[] { "MONKEY", "WITH A", "HAMMER" })
            {
                var row = new VisualElement();
                row.AddToClassList("row");
                if (line == "WITH A") row.AddToClassList("small");
                foreach (char c in line)
                {
                    var block = new Label(c.ToString());
                    block.AddToClassList(c == ' ' ? "gap" : "block");
                    block.AddToClassList("paint" + n % 3);
                    block.style.rotate = new Rotate(((n * 7) % 5 - 2) * 2.4f);
                    n++;
                    row.Add(block);
                }
                logo.Add(row);
            }
        }

        public void Show(Screen screen)
        {
            for (int i = 0; i < screens.Length; i++)
            {
                // The numbers stay visible behind the pause and result panels.
                bool on = i == (int)screen || i == (int)Screen.Play && screen >= Screen.Play;
                screens[i].style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (screen != Screen.Play) SetHint(null);
            if (screen == Screen.Pause) resume.Focus();
        }

        void OnStarted(Level level)
        {
            Fill(hearts, Icon.Shape.Heart, level.Player.Def.health);
            Fill(bolts, Icon.Shape.Bolt, level.Generators.Length);
            loseMark.style.left = Length.Percent(level.Def.loseBelowPercent);
            twoMark.style.left = Length.Percent(level.Def.twoStarsPercent);
            threeMark.style.left = Length.Percent(level.Def.threeStarsPercent);
            SetForest(level.Forest.Percent);
        }

        static void Fill(VisualElement row, Icon.Shape shape, int count)
        {
            row.Clear();
            for (int i = 0; i < count; i++) row.Add(new Icon(shape));
        }

        static void SetCount(VisualElement row, int count)
        {
            for (int i = 0; i < row.childCount; i++) ((Icon)row[i]).On = i < count;
        }

        void Update()
        {
            var level = Level.Current;
            if (!level || !level.Hq) return;
            bool shielded = level.Hq.Shielded;
            SetCount(bolts, level.Hq.GeneratorsLeft);
            goal.text = shielded ? "Smash the generators" : "Smash the HQ";
            bolts.style.display = shielded ? DisplayStyle.Flex : DisplayStyle.None;
            hqBar.style.display = shielded ? DisplayStyle.None : DisplayStyle.Flex;
            hqFill.style.width = Length.Percent(100f * level.Hq.Health / level.Hq.Def.health);
        }

        void SetForest(float percent)
        {
            forest.text = Format(percent);
            if (percent < shownForest) Kick(forest);
            shownForest = percent;
            forestFill.style.width = Length.Percent(percent);
            var def = Level.Current ? Level.Current.Def : null;
            forestFill.EnableInClassList("low", def && percent < def.loseBelowPercent + 10f);
        }

        void SetHealth(int health)
        {
            SetCount(hearts, health);
            Kick(hearts);
        }

        static void Kick(VisualElement e)
        {
            e.AddToClassList("hurt");
            e.schedule.Execute(() => e.RemoveFromClassList("hurt")).StartingIn(150);
        }

        // Rounds down, so the number never looks better than the lose rule says it is.
        static string Format(float percent) => Mathf.FloorToInt(percent + 0.001f) + "%";

        public void ShowBest(float? percent)
        {
            best.text = percent == null ? "" : $"Best: {Format(percent.Value)}";
            best.style.display = percent == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public void ShowSound(bool on) => sound.text = on ? "Sound: on" : "Sound: off";

        /// <summary>The one line of help at the bottom, or null for none.</summary>
        public void SetHint(string text)
        {
            if (text == shownHint) return;
            shownHint = text;
            if (text != null) hint.text = text;
            hint.EnableInClassList("shown", text != null);
        }

        public void ShowResult(LevelResult r, LevelDef def, float? previousBest, bool isBest)
        {
            Show(Screen.Result);
            resultTitle.text = r.Won ? "Forest saved!" : r.Reason;
            resultForest.text = r.Won ? $"{Format(r.ForestPercent)} still standing" : "";
            resultForest.style.display = r.Won ? DisplayStyle.Flex : DisplayStyle.None;
            starRow.style.display = r.Won ? DisplayStyle.Flex : DisplayStyle.None;
            Fill(starRow, Icon.Shape.Star, 3);
            SetCount(starRow, 0);
            for (int i = 0; i < r.Stars; i++)
            {
                var star = (Icon)starRow[i];
                star.schedule.Execute(() => { star.On = true; Kick(star); GameEvents.Raise(Cue.Click, Vector3.zero); }).StartingIn(500 + 350 * i);
            }
            string next = r.Stars == 1 ? $"{def.twoStarsPercent:0}% earns two stars." : r.Stars == 2 ? $"{def.threeStarsPercent:0}% earns three stars." : "";
            string record = isBest && previousBest != null ? $"New best! It was {Format(previousBest.Value)}." : !isBest && previousBest != null ? $"Your best is {Format(previousBest.Value)}." : "";
            resultDetails.text = r.Won ? $"{record} {next}".Trim() : r.Tip;
            again.text = r.Won ? "Play again" : "Try again";
            again.SetEnabled(false);
            again.schedule.Execute(() => { again.SetEnabled(true); again.Focus(); }).StartingIn(ButtonDelay);
            if (isBest) ShowBest(r.ForestPercent);
        }
    }
}
