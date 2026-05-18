using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Menu.Remix.MixedUI;
using Menu.Remix.MixedUI.ValueTypes;
using UnityEngine;

namespace SOCD
{
    public class Config : OptionInterface
    {
        private OpTab mainTab;

        public readonly Configurable<bool> SOCD;
        public readonly Configurable<KeyCode> SOCDKey;
        private UIelement[] mainTabOptions;

        public Config()
        {
            SOCD = config.Bind<bool>("SOCD", true);
            SOCDKey = config.Bind<KeyCode>("SOCDKey", KeyCode.Y);
        }

        public override void Initialize()
        {
            base.Initialize();

            mainTab = new OpTab(this, "Main");

            Tabs = [mainTab];

            mainTabOptions = [
                new OpCheckBox(SOCD, 5f, 527f) { description = "Enable SOCD" },
                new OpLabel(37f, 530f, "Enabled") {alignment = FLabelAlignment.Left, description = "Enable SOCD"},
                new OpKeyBinder(SOCDKey, new Vector2(87f, 524f), new Vector2(120f, 20f), true, OpKeyBinder.BindController.AnyController) { description = "Keybind for SOCD toggle" }
            ];

            mainTab.AddItems(mainTabOptions);
        }

        public override void Update()
        {
            base.Update();

            bool SOCDValue = false;

            foreach (var item in Tabs[0].items)
            {
                if (item is OpCheckBox b)
                {
                    if (b.cfgEntry == SOCD) SOCDValue = b.GetValueBool();
                }
            }

            foreach (var item in Tabs[0].items)
            {
                if (item is OpKeyBinder k2 && k2.cfgEntry == SOCDKey)
                {
                    k2.greyedOut = !SOCDValue;
                }
            }
        }
    }
}
