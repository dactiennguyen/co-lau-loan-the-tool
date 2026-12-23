using System;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.Craft;
using Games.Core.Items;
using Games.Core.Mail;
using Games.Core.Quest;
using Games.Core.Smith;
using Games.Core.Text;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Luật theo loại cửa sổ của <see cref="SmithBench"/> (strategy: Nâng cấp, Luyện đá, 2 ô, Linh thú) và chữ của các enum lỗi
    /// (<c>*ErrorText.Of</c>): giữ đúng giá trị trước khi tách. Không dùng Unity: chạy cả bằng <c>dotnet test</c>.
    /// </summary>
    public class SmithBenchTests
    {
        static SmithBench Bench(SmithMode mode) => new SmithBench(mode, id => new ItemDef { id = id, type = 99, name = "x" });

        [TestCase(SmithMode.Upgrade, SmithJob.Upgrade, "Nâng cấp [thường]", "smith.window.upgrade_prompt", 18, "Nâng cấp", "Bắt đầu")]
        [TestCase(SmithMode.Careful, SmithJob.Upgrade, "Nâng cấp [cẩn thận]", "smith.window.upgrade_prompt", 18, "Nâng cấp", "Bắt đầu")]
        [TestCase(SmithMode.Transmute, SmithJob.Transmute, "Chuyển hoá trang bị", "smith.window.transmute_prompt", 18, "Chuyển hoá", "Bắt đầu")]
        [TestCase(SmithMode.Split, SmithJob.Split, "Tách đá trang bị", "smith.window.split_prompt", 0, "Nâng cấp", "Bắt đầu")]
        [TestCase(SmithMode.FuseLock, SmithJob.Fuse, "Luyện đá [Xu khóa]", "smith.window.fuse_prompt", 24, "Kết hợp", "Kết hợp")]
        [TestCase(SmithMode.FuseXu, SmithJob.Fuse, "Luyện đá [Xu]", "smith.window.fuse_prompt", 24, "Kết hợp", "Kết hợp")]
        [TestCase(SmithMode.Reelement, SmithJob.Reelement, "Đổi hệ trang bị", "smith.window.reelement_prompt", 3, "Kết hợp", "Kết hợp")]
        [TestCase(SmithMode.RingMerge, SmithJob.RingMerge, "Ghép Nhẫn Luyện Ngục", "smith.window.ring_merge_prompt", 2, "Kết hợp", "Kết hợp")]
        [TestCase(SmithMode.SpiritOpen, SmithJob.SpiritOpen, "Khai Linh", "smith.window.spirit_open_prompt", 2, "Kết hợp", "Kết hợp")]
        [TestCase(SmithMode.SpiritWash, SmithJob.SpiritWash, "Tẩy Linh", "smith.window.spirit_wash_prompt", 3, "Kết hợp", "Kết hợp")]
        [TestCase(SmithMode.GearWash, SmithJob.GearWash, "Tẩy cánh, cải trang", "smith.window.gear_wash_prompt", 2, "Kết hợp", "Kết hợp")]
        [TestCase(SmithMode.SpiritRelease, SmithJob.SpiritRelease, "Phóng sinh", "smith.window.spirit_release_prompt", 1, "Kết hợp", "Kết hợp")]
        [TestCase(SmithMode.CharmMerge, SmithJob.CharmMerge, "Ghép bùa", "smith.window.charm_merge_prompt", 0, "Kết hợp", "Kết hợp")]
        public void Each_window_keeps_its_job_title_prompt_and_grid(SmithMode mode, SmithJob job, string title, string promptKey, int grid, string tab, string start)
        {
            string prompt = L.T(promptKey);
            SmithBench b = Bench(mode);
            Assert.AreEqual(job, b.Job);
            Assert.AreEqual(title, b.Title);
            Assert.AreEqual(prompt, b.Prompt);
            Assert.AreEqual(prompt, b.Text, "chữ lúc mở là lời nhắc");
            Assert.AreEqual(grid, b.GridSize);
            Assert.AreEqual(tab, b.TabLabel);
            Assert.AreEqual(start, b.StartLabel);
        }

        [TestCase(SmithMode.Upgrade, false, false, false, true, true)]
        [TestCase(SmithMode.Careful, false, false, false, true, true)]
        [TestCase(SmithMode.Transmute, false, false, false, true, false)]
        [TestCase(SmithMode.Split, false, false, false, false, false)]
        [TestCase(SmithMode.FuseLock, true, false, false, false, false)]
        [TestCase(SmithMode.FuseXu, true, false, false, false, false)]
        [TestCase(SmithMode.Reelement, false, true, false, false, false)]
        [TestCase(SmithMode.RingMerge, false, true, false, false, false)]
        [TestCase(SmithMode.SpiritOpen, false, true, true, false, false)]
        [TestCase(SmithMode.SpiritWash, false, true, true, false, false)]
        [TestCase(SmithMode.SpiritRelease, false, true, true, false, false)]
        [TestCase(SmithMode.CharmMerge, false, false, false, false, false)]
        [TestCase(SmithMode.GearWash, false, true, false, false, false)]
        public void Window_kind_flags_follow_the_mode(SmithMode mode, bool fuse, bool pair, bool spirit, bool rightSlot, bool previewAfter)
        {
            SmithBench b = Bench(mode);
            Assert.AreEqual(fuse, b.IsFuse);
            Assert.AreEqual(pair, b.IsPair);
            Assert.AreEqual(spirit, b.IsSpirit);
            bool charm = mode == SmithMode.CharmMerge;
            Assert.AreEqual(charm, b.IsCharmMerge);
            Assert.AreEqual(fuse || pair || charm, b.IsGrid);
            Assert.AreEqual(fuse || pair || charm, b.AsksWhenEmpty);
            Assert.AreEqual(rightSlot, b.HasRightSlot);
            Assert.AreEqual(previewAfter, b.WantsPreviewAfterResult);
        }

        /// <summary>Món mẫu cho <see cref="SmithBench.Accepts"/>: mã 1000+ là trang bị (loại 1, áo), 423 thú cưng (loại 5), còn lại loại 22.</summary>
        static SmithBench Kinds(SmithMode mode) => new SmithBench(mode,
            id => new ItemDef { id = id, type = id >= 1000 ? 1 : id == 423 ? SmithSpec.PetType : 22, name = "x" });

        // Cột: áo +0, áo +3, đá, bùa, vật phẩm Chuyển hoá, Linh Châu, nhẫn Luyện Ngục, thú cưng, Khai Linh Đan (717).
        [TestCase(SmithMode.Upgrade, true, true, true, true, false, false, false, false, false)]
        [TestCase(SmithMode.Careful, true, true, true, true, false, false, false, false, false)]
        [TestCase(SmithMode.Transmute, true, true, false, false, true, false, false, false, false)]
        [TestCase(SmithMode.Split, false, true, false, false, false, false, false, false, false)]
        [TestCase(SmithMode.FuseLock, false, false, true, false, false, false, false, false, false)]
        [TestCase(SmithMode.FuseXu, false, false, true, false, false, false, false, false, false)]
        [TestCase(SmithMode.Reelement, true, true, false, false, false, true, false, false, false)]
        [TestCase(SmithMode.RingMerge, false, false, false, false, false, false, true, false, false)]
        [TestCase(SmithMode.SpiritOpen, false, false, false, false, false, false, false, true, true)]
        [TestCase(SmithMode.SpiritWash, false, false, false, false, false, false, false, true, false)]
        [TestCase(SmithMode.SpiritRelease, false, false, false, false, false, false, false, true, false)]
        [TestCase(SmithMode.CharmMerge, false, false, false, true, true, false, false, false, false)]
        [TestCase(SmithMode.GearWash, false, false, false, false, false, false, false, false, false)]
        public void The_bag_tab_lists_only_what_the_window_takes(SmithMode mode, bool gear0, bool gear3, bool stone, bool charm, bool transmuter,
            bool linhChau, bool hellRing, bool pet, bool pill)
        {
            SmithBench b = Kinds(mode);
            bool Takes(int id, int plus = 0) => b.Accepts(new ItemStack { ItemId = id, Plus = plus });
            Assert.AreEqual(new[] { gear0, gear3, stone, charm, transmuter, linhChau, hellRing, pet, pill },
                new[]
                {
                    Takes(1000), Takes(1000, 3), Takes(ItemSpec.StoneFirst), Takes(SmithSpec.CharmFirst), Takes(SmithSpec.TransmuterFirst),
                    Takes(SmithSpec.LinhChauFirst), Takes(SmithSpec.RingTiers[0]), Takes(423), Takes(717),
                });
            Assert.IsFalse(b.Accepts(null));
            Assert.AreEqual(charm, Takes(SmithSpec.CharmTop), "bùa thần cấp như các bùa kia");
            Assert.AreEqual(transmuter, Takes(SmithSpec.TransmuterTop), "Chuyển hoá siêu cấp như ba cấp kia");
        }

        /// <summary>Vật phẩm riêng của Khai Linh, Tẩy Linh, Tẩy cánh / cải trang: mỗi tab chỉ hiện món của việc đó.</summary>
        [Test]
        public void Spirit_and_wash_tabs_list_only_their_own_items()
        {
            var own = new[] { SmithSpec.SpiritPill, SmithSpec.SpiritWashCharm, SmithSpec.SpiritKeepCharm, SmithSpec.WingWashCharm, SmithSpec.CostumeWashCharm };
            int[] Listed(SmithMode mode) => System.Array.FindAll(own, id => Kinds(mode).Accepts(new ItemStack { ItemId = id, Quantity = 1 }));
            Assert.AreEqual(new[] { SmithSpec.SpiritPill }, Listed(SmithMode.SpiritOpen));
            Assert.AreEqual(new[] { SmithSpec.SpiritWashCharm, SmithSpec.SpiritKeepCharm }, Listed(SmithMode.SpiritWash));
            Assert.IsEmpty(Listed(SmithMode.SpiritRelease));
            Assert.AreEqual(new[] { SmithSpec.WingWashCharm, SmithSpec.CostumeWashCharm }, Listed(SmithMode.GearWash));
        }

        [TestCase(SmithSpec.WingType)]
        [TestCase(SmithSpec.CostumeType)]
        public void Wings_and_costumes_are_listed_for_upgrade_but_not_for_reelement(int type)
        {
            SmithBench Wing(SmithMode mode) => new SmithBench(mode, id => new ItemDef { id = id, type = type, name = "x" });
            var wing = new ItemStack { ItemId = 396, Plus = 2 };
            Assert.IsTrue(Wing(SmithMode.Upgrade).Accepts(wing));
            Assert.IsTrue(Wing(SmithMode.Split).Accepts(wing));
            Assert.IsFalse(Wing(SmithMode.Reelement).Accepts(wing));
            Assert.IsTrue(Wing(SmithMode.GearWash).Accepts(wing));
            wing.Term = new CostumeTerm(CostumeTermKind.Ended);
            Assert.IsFalse(Wing(SmithMode.Upgrade).Accepts(wing), "hết hạn: không nâng nữa");
            Assert.IsTrue(Wing(SmithMode.Split).Accepts(wing), "vẫn tách lấy lại đá");
            Assert.IsFalse(Wing(SmithMode.GearWash).Accepts(wing), "hết hạn: không tẩy nữa");
        }

        /// <summary>Nhẫn Luyện Ngục không cường hoá; nhẫn đã +N từ trước vẫn tách đá, làm nguồn Chuyển hoá.</summary>
        [Test]
        public void Hell_rings_are_never_upgraded_but_can_give_stones_back()
        {
            SmithBench Ring(SmithMode mode) => new SmithBench(mode, id => new ItemDef { id = id, type = 8, name = "x" });
            foreach (int id in SmithSpec.RingTiers)
            {
                var plain = new ItemStack { ItemId = id, Quantity = 1 };
                var raised = new ItemStack { ItemId = id, Quantity = 1, Plus = 4 };
                foreach (SmithMode mode in new[] { SmithMode.Upgrade, SmithMode.Careful })
                    foreach (ItemStack ring in new[] { plain, raised })
                    {
                        Assert.IsFalse(Ring(mode).Accepts(ring));
                        Assert.AreEqual(SmithError.NotSuitable, Ring(mode).Put(1, ring, 1));
                    }
                Assert.IsFalse(Ring(SmithMode.Transmute).Accepts(plain));
                Assert.AreEqual(SmithError.NotSuitable, Ring(SmithMode.Transmute).Put(1, plain, 1));
                foreach (SmithMode mode in new[] { SmithMode.Transmute, SmithMode.Split })
                {
                    Assert.IsTrue(Ring(mode).Accepts(raised));
                    Assert.AreEqual(SmithError.None, Ring(mode).Put(1, raised, 1));
                }
                Assert.IsTrue(Ring(SmithMode.RingMerge).Accepts(plain));
            }
        }

        [Test]
        public void An_unknown_mode_falls_back_to_plain_upgrade()
        {
            SmithBench b = Bench((SmithMode)99);
            Assert.AreEqual((SmithJob.Upgrade, SmithSpec.Window.Upgrade, SmithSpec.UpgradeSlots), (b.Job, b.Title, b.GridSize));
        }

        [Test]
        public void Smith_errors_keep_the_old_sentences()
        {
            Assert.IsNull(SmithErrorText.Of(SmithError.None));
            Assert.AreEqual("", SmithErrorText.Of(SmithError.NothingPlaced));
            Assert.AreEqual("Vật phẩm đã thay đổi, vui lòng chọn lại.", SmithErrorText.Of(SmithError.ItemChanged));
            Assert.AreEqual("Vật phẩm này đã được chọn rồi", SmithErrorText.Of(SmithError.AlreadyPicked));
            Assert.AreEqual("Vật phẩm không phù hợp", SmithErrorText.Of(SmithError.NotSuitable));
            Assert.AreEqual("Cần trang bị nguồn (đã cường hoá), trang bị đích (+0) và vật phẩm Chuyển hoá", SmithErrorText.Of(SmithError.TransmuteNeed));
            Assert.AreEqual("Tối đa 18 viên đá", SmithErrorText.Of(SmithError.GridFull, 18));
            Assert.AreEqual("Cần chọn đá số lượng 2 đến 24", SmithErrorText.Of(SmithError.FuseGridFull));
            Assert.AreEqual("Tối đa 4 bùa mỗi lần ghép", SmithErrorText.Of(SmithError.CharmGridFull, 4));
            Assert.AreEqual("Cần các bùa cùng loại, cùng cấp", SmithErrorText.Of(SmithError.CharmSameKind));
            Assert.AreEqual("Cần chọn trang bị đã nâng cấp", SmithErrorText.Of(SmithError.NotUpgraded));
            Assert.AreEqual("Đã đủ nguyên liệu cần thiết", SmithErrorText.Of(SmithError.Enough));
            Assert.AreEqual("Chưa đủ nguyên liệu. Vui lòng thử lại!", SmithErrorText.Of(SmithError.NotEnough));
        }

        [Test]
        public void Every_error_member_has_a_sentence()
        {
            foreach (SmithError e in Enum.GetValues(typeof(SmithError)))
                if (e != SmithError.None && e != SmithError.NothingPlaced) Assert.IsNotEmpty(SmithErrorText.Of(e, 18), e.ToString());
            foreach (CraftError e in Enum.GetValues(typeof(CraftError)))
                if (e != CraftError.None && e != CraftError.NothingPlaced) Assert.IsNotEmpty(CraftErrorText.Of(e), e.ToString());
            foreach (AccountError e in Enum.GetValues(typeof(AccountError)))
                if (e != AccountError.None) Assert.IsNotEmpty(AccountErrorText.Of(e), e.ToString());
            foreach (MailError e in Enum.GetValues(typeof(MailError)))
                if (e != MailError.None) Assert.IsNotEmpty(MailErrorText.Of(e), e.ToString());
            foreach (AutoFarmError e in Enum.GetValues(typeof(AutoFarmError)))
                if (e != AutoFarmError.None && e != AutoFarmError.Handled) Assert.IsNotEmpty(AutoFarmErrorText.Of(e, 10), e.ToString());
            foreach (QuestPathError e in Enum.GetValues(typeof(QuestPathError)))
                if (e != QuestPathError.None) Assert.IsNotEmpty(QuestPathErrorText.Of(e), e.ToString());
            Assert.IsNotEmpty(AttributeErrorText.Of(AttributeError.BadAmount));
        }

        [Test]
        public void Craft_errors_keep_the_old_sentences()
        {
            Assert.IsNull(CraftErrorText.Of(CraftError.None));
            Assert.AreEqual("", CraftErrorText.Of(CraftError.NothingPlaced));
            Assert.AreEqual("Đã đủ nguyên liệu cần thiết\nchữ cửa sổ", CraftErrorText.Of(CraftError.Enough, "chữ cửa sổ"));
            Assert.AreEqual("Cần 20 Băng Tâm (đang có 2)", CraftErrorText.Of(new CraftRefusal(CraftError.IceLack, 20, "Băng Tâm", 2), ""));
            Assert.AreEqual("Chưa đủ nguyên liệu. Vui lòng thử lại!", CraftErrorText.Of(CraftError.NotEnough));
        }

        [Test]
        public void Quest_path_and_auto_errors_keep_the_old_sentences()
        {
            Assert.AreEqual("Bước này không tự tìm đường được", QuestPathErrorText.Of(QuestPathError.NotRoutable));
            Assert.AreEqual("Không tìm được đường tới đích", QuestPathErrorText.Of(QuestPathError.NoRoute));
            Assert.AreEqual("Bị kẹt, đã dừng tìm đường", QuestPathErrorText.Of(QuestPathError.Stuck));
            Assert.AreEqual("Hãy chọn ít nhất một loại quái.", AutoFarmErrorText.Of(AutoFarmError.PickMob));
            Assert.AreEqual("Đạt cấp 12 để dùng tự động.", AutoFarmErrorText.Of(AutoFarmError.LevelTooLow, 12));
            Assert.AreEqual("", AutoFarmErrorText.Of(AutoFarmError.Handled));
            Assert.AreEqual("Chưa chọn vật phẩm để gửi!", MailErrorText.Of(MailError.NoItem));
        }
    }
}
