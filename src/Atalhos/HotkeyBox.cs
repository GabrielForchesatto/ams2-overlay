using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace AMS2Overlay
{
    /// <summary>
    /// Caixa que grava um atalho: clique, aperte a tecla ou combinação e pronto.
    /// Grava exatamente o que foi apertado (8, Num 9, Ctrl + 9, Alt + F2...). Esc cancela.
    /// </summary>
    public sealed class HotkeyBox : Control
    {
        public event Action<string> Recorded;
        public event Action Cancelled;
        public event Action Started;
        public bool Capturing { get; private set; }
        string value = Hotkeys.None, partial;
        public Color Back = Color.FromArgb(44, 48, 57), Live = Color.FromArgb(0, 92, 150), Border = Color.FromArgb(70, 76, 90);

        public HotkeyBox()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            ForeColor = Color.FromArgb(236, 239, 243);
            Font = new System.Drawing.Font("Segoe UI", 10.5f * Lz.K, System.Drawing.FontStyle.Bold);
        }

        public string Value { get { return value; } set { this.value = string.IsNullOrEmpty(value) ? Hotkeys.None : value; Invalidate(); } }

        // v4.0: durante a gravação, também vale um botão ou o d-pad do volante (lido a cada 40 ms; fora dela, nada roda)
        System.Windows.Forms.Timer joyTimer;
        uint[] joyBase; int[] joyPov;
        /// <summary>Falso nos testes do painel: não consulta os volantes.</summary>
        public static bool JoyCapture = true;

        void JoyTick(object s, EventArgs e)
        {
            if (!Capturing) { joyTimer.Stop(); return; }
            string v = JoyInput.FirstPressed(ref joyBase, ref joyPov);
            if (v == null) return;
            joyTimer.Stop();
            value = v; Capturing = false; partial = null; Invalidate();
            if (Recorded != null) Recorded(v);
        }

        public void Start()
        {
            if (Capturing) return;
            Capturing = true; partial = null;
            if (JoyCapture)
            {
                if (joyTimer == null) { joyTimer = new System.Windows.Forms.Timer { Interval = 40 }; joyTimer.Tick += JoyTick; }
                joyBase = null; joyPov = null;
                joyTimer.Start();
            }
            if (CanFocus) Focus();
            Invalidate();
            if (Started != null) Started();
        }

        public void Cancel()
        {
            if (!Capturing) return;
            Capturing = false; partial = null; Invalidate();
            if (Cancelled != null) Cancelled();
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) Start(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Cancel(); }
        protected override bool IsInputKey(Keys keyData) { return Capturing || base.IsInputKey(keyData); }

        const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104, WM_KEYUP = 0x101, WM_SYSKEYUP = 0x105, WM_SYSCHAR = 0x106, WM_CHAR = 0x102;

        /// <summary>Recebe toda tecla antes do formulário (Tab, Enter, Alt + tecla, F10...).</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (Capturing && (msg.Msg == WM_KEYDOWN || msg.Msg == WM_SYSKEYDOWN)) { Record(keyData); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override bool ProcessDialogKey(Keys keyData) { return Capturing || base.ProcessDialogKey(keyData); }

        protected override void WndProc(ref Message m)
        {
            if (Capturing)
            {
                // soltar o Alt sozinho abriria o menu da janela; durante a gravação, ignora
                if (m.Msg == WM_SYSKEYUP || m.Msg == WM_SYSCHAR || m.Msg == WM_CHAR) return;
                if (m.Msg == WM_KEYUP)
                {
                    Keys k = (Keys)(int)m.WParam;
                    if (Hotkeys.IsModifierKey(k)) { uint mods = Hotkeys.ModsFrom(ModifierKeys); partial = mods == 0 ? null : Hotkeys.DisplayMods(mods) + "..."; Invalidate(); }
                    return;
                }
            }
            base.WndProc(ref m);
        }

        void Record(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            uint mods = Hotkeys.ModsFrom(keyData & Keys.Modifiers);
            if (Hotkeys.IsModifierKey(key)) { partial = Hotkeys.DisplayMods(mods) + "..."; Invalidate(); return; }
            if (key == Keys.Escape && mods == 0) { Cancel(); return; }
            if (key == Keys.None) return;
            string s = Hotkeys.Format(mods, key);
            value = s; Capturing = false; partial = null; Invalidate();
            if (Recorded != null) Recorded(s);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            System.Drawing.Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Color bg = Capturing ? Live : Back;
            using (System.Drawing.Drawing2D.GraphicsPath p = Theme.RoundPath(0.5f, 0.5f, Width - 1, Height - 1, 6 * Lz.K))
            {
                using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, p);
                using (Pen pen = new Pen(Capturing ? Color.FromArgb(28, 166, 255) : (Focused ? Color.FromArgb(110, 120, 140) : Border), Capturing ? 2 : 1)) g.DrawPath(pen, p);
            }
            string text = Capturing ? (partial ?? "Tecla ou botão do volante...") : Hotkeys.Display(value);
            Color fc = Capturing && partial == null ? Color.FromArgb(200, 225, 245) : (value == Hotkeys.None && !Capturing ? Color.FromArgb(138, 147, 160) : ForeColor);
            TextRenderer.DrawText(g, text, Font, ClientRectangle, fc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}
