using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace MonkeyHammer
{
    /// <summary>Forest %, health, towers left and the result text. Only listens; never changes the game.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        VisualElement hearts, forestFill, loseMark, result;
        Label forest, best, towers, title, details, hint;

        float shownForest;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            hearts = root.Q("hearts");
            forestFill = root.Q("forest-fill");
            loseMark = root.Q("lose-mark");
            result = root.Q("result");
            forest = root.Q<Label>("forest");
            best = root.Q<Label>("best");
            towers = root.Q<Label>("towers");
            title = root.Q<Label>("title");
            details = root.Q<Label>("details");
            hint = root.Q<Label>("hint");
            GameEvents.LevelStarted += OnStarted;
            GameEvents.ForestChanged += SetForest;
            GameEvents.PlayerHit += SetHealth;
            GameEvents.TowerDestroyed += OnTower;
        }

        void OnDisable()
        {
            GameEvents.LevelStarted -= OnStarted;
            GameEvents.ForestChanged -= SetForest;
            GameEvents.PlayerHit -= SetHealth;
            GameEvents.TowerDestroyed -= OnTower;
        }

        void OnStarted(Level level)
        {
            hearts.Clear();
            for (int i = 0; i < level.Player.Def.health; i++)
            {
                var heart = new VisualElement();
                heart.AddToClassList("heart");
                hearts.Add(heart);
            }
            loseMark.style.left = Length.Percent(level.Def.loseBelowPercent);
            result.style.display = DisplayStyle.None;
            hint.style.display = DisplayStyle.Flex;
            SetForest(level.Forest.Percent);
            SetTowers(level);
        }

        void OnTower(Structure structure)
        {
            hint.style.display = DisplayStyle.None;
            SetTowers(Level.Current);
        }

        void SetTowers(Level level) => towers.text = level.Hq.Shielded ? $"HQ shielded\nGenerators left: {level.Hq.GeneratorsLeft}" : "HQ shield is down";

        void SetForest(float percent)
        {
            forest.text = Format(percent);
            if (percent < shownForest)
            {
                forest.AddToClassList("hurt");
                forest.schedule.Execute(() => forest.RemoveFromClassList("hurt")).StartingIn(300);
            }
            shownForest = percent;
            forestFill.style.width = Length.Percent(percent);
        }

        void SetHealth(int health)
        {
            for (int i = 0; i < hearts.childCount; i++) hearts[i].EnableInClassList("lost", i >= health);
        }

        // Rounds down, so the number never looks better than the lose rule says it is.
        static string Format(float percent) => Mathf.FloorToInt(percent + 0.001f) + "%";

        public void ShowBest(float? percent) => best.text = percent == null ? "" : $"Best {Format(percent.Value)}";

        public void ShowResult(LevelResult r, float? previousBest, bool isBest)
        {
            title.text = r.Won ? $"Forest saved: {Format(r.ForestPercent)}" : r.Reason;
            var lines = new List<string>();
            if (isBest) lines.Add(previousBest == null ? "First win" : $"New best. It was {Format(previousBest.Value)}");
            else if (previousBest != null) lines.Add($"Best {Format(previousBest.Value)}");
            lines.Add("R to try again");
            details.text = string.Join("\n", lines);
            hint.style.display = DisplayStyle.None;
            result.style.display = DisplayStyle.Flex;
            if (isBest) ShowBest(r.ForestPercent);
        }
    }
}
