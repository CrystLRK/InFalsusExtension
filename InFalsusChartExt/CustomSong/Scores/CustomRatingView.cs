using System;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
using UnityEngine.UI;

namespace InFalsusChartExt
{
    // The settings modal owns the input lease. This view owns only its canvas and current page.
    internal sealed class CustomRatingView : IDisposable
    {
        private const int PageSize = 10;
        private readonly GameObject _root;
        private readonly RuntimeCanvasUi.CanvasButton _back, _previous, _next;
        private readonly Text _total, _pageNumber, _status;
        private readonly Text[,] _cells = new Text[PageSize, 6];
        private CustomRating.Board _board;
        private long _generation;
        private int _page;

        internal CustomRatingView()
        {
            _root = RuntimeCanvasUi.CreateCanvas("IFCE_CustomRating", short.MaxValue).gameObject;
            try
            {
                var shade = RuntimeCanvasUi.CreateFullScreenPanel(_root.transform, new Color(0, 0, 0, .64f));
                var center = new Vector2(.5f, .5f);
                var panel = RuntimeCanvasUi.CreatePanel(shade, new Vector2(720, 540), Vector2.zero,
                    new Color(0, 0, 0, .86f), center, center);
                Text Label(string value, int x, int y, int width, int size = 16, bool right = false) =>
                    RuntimeCanvasUi.CreateText(panel, value, size, new Vector2(width, 30), new Vector2(x, -y),
                        right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                RuntimeCanvasUi.CanvasButton Button(string text, int x, int y) =>
                    RuntimeCanvasUi.CreateButton(panel, text, new Vector2(90, 34), new Vector2(x, -y), null);
                Label("自制 B30", 22, 16, 160, 22);
                _total = Label("", 185, 16, 400, 20);
                _back = Button("返回", 608, 14);
                string[] headers = { "#", "曲目", "难度", "定数", "分数", "单曲评级" };
                int[] offsets = { 22, 65, 343, 407, 478, 604, 708 };
                for (int c = 0; c < headers.Length; ++c)
                {
                    int width = offsets[c + 1] - offsets[c] - 10;
                    Label(headers[c], offsets[c], 61, width, 15, c >= 3).color = Color.gray;
                    for (int i = 0; i < PageSize; ++i)
                    {
                        int y = 97 + 34 * i;
                        Text text;
                        if (c == 1)
                        {
                            var size = new Vector2(width, 30);
                            var clip = RuntimeCanvasUi.CreatePanel(panel, size, new Vector2(offsets[c], -y), Color.clear);
                            clip.gameObject.AddComponent<RectMask2D>();
                            text = RuntimeCanvasUi.CreateText(clip, "", 16, size, Vector2.zero);
                            text.horizontalOverflow = HorizontalWrapMode.Overflow;
                        }
                        else text = Label("", offsets[c], y, width, 16, c >= 3);
                        text.supportRichText = false;
                        _cells[i, c] = text;
                    }
                }
                _status = Label("", 22, 436, 680, 15);
                _previous = Button("上一页", 22, 484);
                _next = Button("下一页", 122, 484);
                _pageNumber = Label("", 234, 486, 200);
                Reload();
            }
            catch { Dispose(); throw; }
        }

        internal void CheckLibrary()
        {
            if (_generation != (CustomSongRuntime.Generations.Active?.Number ?? 0)) Reload();
        }

        private void Reload()
        {
            _generation = (CustomSongRuntime.Generations.Active?.Number ?? 0);
            _page = 0;
            try
            {
                _board = CustomRating.Snapshot();
                _status.text = _board.Rows.Count == 0 ? "暂无成绩" : "仅统计已开启评级时完整手打的自制谱。";
            }
            catch (Exception error)
            {
                _board = new CustomRating.Board(new(), 0);
                _status.text = "评级数据读取失败，已保留原文件。";
                ChartExtMod.Log.Warning("[CustomRating] read: " + error.Message);
            }
            Draw();
        }

        private int Pages => Math.Max(1, (_board.Rows.Count + PageSize - 1) / PageSize);

        internal bool BackRequested(Vector2 point)
        {
            if (RuntimeCanvasUi.Contains(_back, point)) return true;
            if (_page > 0 && RuntimeCanvasUi.Contains(_previous, point)) _page--;
            else if (_page + 1 < Pages && RuntimeCanvasUi.Contains(_next, point)) _page++;
            else return false;
            Draw();
            return false;
        }

        private void Draw()
        {
            _total.text = _board.Rows.Count == 0 ? "总评  —" : $"总评  {_board.Total:F4}";
            for (int i = 0; i < PageSize; i++)
            {
                int index = _page * PageSize + i;
                if (index >= _board.Rows.Count)
                {
                    for (int c = 0; c < 6; c++) _cells[i, c].text = "";
                    continue;
                }
                var row = _board.Rows[index];
                _cells[i, 0].text = (index + 1).ToString();
                _cells[i, 1].text = row.Title;
                _cells[i, 2].text = row.Difficulty;
                _cells[i, 3].text = row.Constant.ToString("0.0");
                _cells[i, 4].text = row.Score.ToString();
                _cells[i, 5].text = row.Rating.ToString("F4");
            }
            _previous.Label.color = _page > 0 ? Color.white : Color.gray;
            _next.Label.color = _page + 1 < Pages ? Color.white : Color.gray;
            _pageNumber.text = $"{_page + 1} / {Pages}";
        }

        public void Dispose()
        {
            _root.SetActive(false);
            UnityEngine.Object.Destroy(_root);
        }
    }
}
