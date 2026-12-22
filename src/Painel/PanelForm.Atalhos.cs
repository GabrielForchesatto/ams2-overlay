using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace AMS2Overlay
{
    sealed partial class PanelForm
    {
        // ------------------------------------------------------------ ATALHOS
        readonly Dictionary<int, HotkeyBox> hkBoxes = new Dictionary<int, HotkeyBox>();
        readonly Dictionary<int, Label> hkStatus = new Dictionary<int, Label>();
        readonly Dictionary<int, string> hkNote = new Dictionary<int, string>();
        CheckBox hkEverywhere;

        Panel BuildHotkeys()
        {
            Panel p = Page("Teclas de atalho", "Clique na caixa e aperte a tecla, a combinação ou um botão do volante (d-pad incluso). Esc cancela.");
            int y = 92;
            foreach (Hotkeys.Action a in Hotkeys.All)
            {
                Hotkeys.Action act = a;
                Panel row = Card(24, y, 740, 34); // 12 ações (v5.1): linhas baixas para caber tudo na página
                Label al = Wrap(a.Label, 16, 0, 304, 34, Fg); al.TextAlign = ContentAlignment.MiddleLeft; row.Controls.Add(al);
                HotkeyBox box = new HotkeyBox { Location = new Point(326, 4), Size = new Size(204, 26), Back = Bg3, Border = Color.FromArgb(70, 76, 90) };
                box.Started += () => { app.SuspendHotkeys(); hkNote.Clear(); UpdateHotkeyStatus(); };
                box.Cancelled += () => { app.ApplyHotkeys(); UpdateHotkeyStatus(); };
                box.Recorded += (val) => Recorded(act, val);
                Button clear = Btn("Limpar", 538, 4, 72, false); clear.Height = 26;
                clear.Click += (s, e) => { cfg.Set("atalhos", act.Key, Hotkeys.None); cfg.Save(); app.ApplyHotkeys(); LoadHotkeys(); };
                Label st = Wrap("", 618, 0, 118, 34, Dim);
                st.TextAlign = ContentAlignment.MiddleLeft;
                row.Controls.Add(box); row.Controls.Add(clear); row.Controls.Add(st);
                hkBoxes[a.Id] = box; hkStatus[a.Id] = st;
                p.Controls.Add(row);
                y += 38;
            }
            hkEverywhere = Chk("Atalhos do teclado valem em qualquer programa", 26, y + 2);
            hkEverywhere.CheckedChanged += (s, e) => { if (loading) return; cfg.Set("geral", "atalhos_em_tudo", hkEverywhere.Checked); cfg.Save(); app.ApplyHotkeys(); UpdateHotkeyStatus(); };
            p.Controls.Add(hkEverywhere);
            p.Controls.Add(Wrap("Desligado (recomendado): os atalhos só valem com o AMS2 na frente; nos outros programas, Ctrl+W, Ctrl+T etc. funcionam normalmente. " +
                                "\"Abrir este painel\" com Ctrl ou Alt vale sempre.", 26, y + 28, 740, 40, Dim));
            p.Controls.Add(Wrap("A tecla ou o botão também chega ao jogo: evite um que o jogo já use. \"Volante\" sem número responde a qualquer volante ou controle.", 26, y + 70, 740, 40, Dim));
            Button bDef = Btn("Restaurar padrões", 570, y - 2, 190, false);
            bDef.Height = 30; // v5.1: 12 ações; o texto de baixo começa logo depois
            bDef.Click += (s, e) =>
            {
                foreach (Hotkeys.Action a in Hotkeys.All) cfg.Set("atalhos", a.Key, a.Default);
                cfg.Save(); app.ApplyHotkeys(); hkNote.Clear(); LoadHotkeys();
            };
            p.Controls.Add(bDef);
            return p;
        }

        /// <summary>Gravou uma tecla: salva, tira de outra ação que usava a mesma e registra de novo.</summary>
        void Recorded(Hotkeys.Action act, string val)
        {
            uint m1; Keys k1;
            Hotkeys.Parse(val, out m1, out k1);
            hkNote.Clear();
            foreach (Hotkeys.Action o in Hotkeys.All)
            {
                if (o.Id == act.Id) continue;
                uint m2; Keys k2;
                string ov = Hotkeys.Get(cfg, o);
                bool sameJoy = val.StartsWith("Joy", StringComparison.OrdinalIgnoreCase) && string.Equals(ov, val, StringComparison.OrdinalIgnoreCase);
                if (sameJoy || (k1 != Keys.None && Hotkeys.Parse(ov, out m2, out k2) && m2 == m1 && k2 == k1))
                {
                    cfg.Set("atalhos", o.Key, Hotkeys.None);
                    hkNote[o.Id] = "removida: agora é de outra ação";
                }
            }
            cfg.Set("atalhos", act.Key, val);
            cfg.Save();
            app.ApplyHotkeys();
            LoadHotkeys();
        }

        void LoadHotkeys()
        {
            foreach (Hotkeys.Action a in Hotkeys.All) if (!hkBoxes[a.Id].Capturing) hkBoxes[a.Id].Value = Hotkeys.Get(cfg, a);
            if (hkEverywhere != null) hkEverywhere.Checked = Hotkeys.Everywhere(cfg);
            UpdateHotkeyStatus();
        }

        void UpdateHotkeyStatus()
        {
            foreach (Hotkeys.Action a in Hotkeys.All)
            {
                Label st = hkStatus[a.Id];
                string note;
                if (hkBoxes[a.Id].Capturing) { st.Text = "gravando..."; st.ForeColor = Acc; continue; }
                if (hkNote.TryGetValue(a.Id, out note)) { st.Text = note; st.ForeColor = Warn; continue; }
                App.HkState state;
                if (!app.HotkeyState.TryGetValue(a.Id, out state)) state = App.HkState.Off;
                switch (state)
                {
                    case App.HkState.Active: st.Text = "ativo sempre"; st.ForeColor = Ok; break;
                    case App.HkState.GameOnly: st.Text = "ativo no jogo"; st.ForeColor = Ok; break; // v4.4: cabe na coluna
                    case App.HkState.GameOnlyBusy: st.Text = "ocupada por outro programa"; st.ForeColor = Bad; break;
                    case App.HkState.Busy: st.Text = "ocupada por outro programa"; st.ForeColor = Bad; break;
                    case App.HkState.Invalid: st.Text = "inválida"; st.ForeColor = Bad; break;
                    default: st.Text = "desligado"; st.ForeColor = Dim; break;
                }
            }
        }
    }
}
