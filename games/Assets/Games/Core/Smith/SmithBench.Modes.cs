using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Items;
using Window = Games.Core.Smith.SmithSpec.Window;

namespace Games.Core.Smith
{
    public sealed partial class SmithBench
    {
        /// <summary>
        /// Luật riêng của từng loại cửa sổ Pháp sư (strategy): tiêu đề, lời nhắc, số ô, món nào đặt được, kết quả Bắt đầu. Năm loại:
        /// <see cref="UpgradeRules"/> (<c>sqjf</c>: Nâng cấp, Chuyển hoá, Tách đá), <see cref="FuseRules"/> (<c>sqad</c>: Luyện đá),
        /// <see cref="CharmRules"/> (Ghép bùa), <see cref="PairRules"/> (Đổi hệ, Ghép Nhẫn), <see cref="SpiritRules"/> (Linh thú) và <see cref="GearWashRules"/>. Lớp lồng nên đọc/ghi được trạng thái
        /// của <see cref="SmithBench"/> mà không mở ra ngoài.
        /// </summary>
        abstract class WindowRules
        {
            protected WindowRules(SmithMode mode, SmithJob job, string title, string prompt, int gridSize)
            {
                Mode = mode;
                Job = job;
                Title = title;
                Prompt = prompt;
                GridSize = gridSize;
            }

            public SmithMode Mode { get; }
            public SmithJob Job { get; }
            public string Title { get; }
            public virtual string Prompt { get; }
            public int GridSize { get; }

            public virtual bool IsFuse => false;
            public virtual bool IsPair => false;
            public virtual bool IsSpirit => false;
            public virtual bool IsCharmMerge => false;
            /// <summary><see cref="SmithBench.AsksWhenEmpty"/>.</summary>
            public virtual bool AsksWhenEmpty => false;
            /// <summary>Chữ nút Bắt đầu của cửa sổ (<see cref="SmithSpec.StartFor"/>); null: "Bắt đầu" (lưới: chữ của Luyện đá).</summary>
            public virtual string? StartText => SmithSpec.StartFor(Mode);
            /// <summary>
            /// Báo giá cũ hết hiệu lực khi món đặt hay lựa chọn đổi (đặt, bỏ ra, đổi cấp hay loại nguyên liệu): nút Bắt đầu tắt tới lần báo giá
            /// sau. Các cửa sổ bảo thạch như vậy vì số búa, số viên, cấp đá làm đổi phí và tỉ lệ.
            /// </summary>
            public virtual bool RequotesOnChange => false;
            public virtual bool WantsPreviewAfterResult => false;

            /// <summary>Món đặt từng cái và cộng dồn từ một chồng (ngoài đá, bùa): búa, vật phẩm nâng sao, bảo thạch của Dung hợp.</summary>
            public virtual bool ByUnit(int itemId) => false;

            /// <summary><see cref="SmithBench.StartLit"/>.</summary>
            public virtual bool Lit(SmithBench b) => b.IsGrid ? b.GridUnits > 0 : b.Main != null && b.Ready;

            /// <summary>Bấm Bắt đầu khi chưa có gì để làm (<see cref="SmithError.NothingPlaced"/>).</summary>
            public virtual bool Nothing(SmithBench b) => b.IsGrid ? b.GridUnits == 0 : b.Main == null;

            /// <summary>Các món đã đặt ở lại cửa sổ sau kết quả <paramref name="r"/> (<see cref="SmithBench.AsksAfterResult"/>).</summary>
            public virtual bool KeepsPlaced(SmithResult r) => false;

            /// <summary>Cửa sổ không đặt món mà vẫn hỏi lại sau một kết quả (Chế Tạo Bảo Thạch: còn đủ nguyên liệu thì nút sáng lại).</summary>
            public virtual bool AsksAfterResult => false;

            /// <summary>Món đang đặt theo ô túi khi túi đổi (<see cref="SmithBench.SyncPlaced"/>).</summary>
            public virtual bool SyncsPlaced => false;

            /// <summary>Bảng chọn hiện thêm món đang mặc (<see cref="SmithWorn"/>).</summary>
            public virtual bool TakesWorn => false;

            /// <summary>
            /// Món túi <paramref name="bag"/> có đặt được vào cửa sổ này không (game gốc hiện cả túi [Đo J1]). Server vẫn kiểm lại ở lần
            /// hỏi giá.
            /// </summary>
            public abstract bool Accepts(SmithBench b, ItemStack bag);

            /// <summary>Không có tab, món chọn ở bảng mở từ dấu "+" (<see cref="SmithBench.UsesPickers"/>).</summary>
            public virtual bool UsesPickers => false;

            /// <summary>Đặt món; trả lỗi, hay <see cref="SmithError.None"/> khi đã đặt (người gọi tăng <see cref="Version"/>).</summary>
            public abstract SmithError Put(SmithBench b, int slot, ItemStack bag, int qty);

            /// <summary>Chữ, cờ sẵn sàng và món ô trái/phải sau Bắt đầu; trả chỉ số món đầu tiên của <c>r.Items</c> còn lại cho lưới.</summary>
            public abstract int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack);

            /// <summary>Luật của cửa sổ <paramref name="mode"/>; giá trị lạ dùng Nâng cấp [thường] như trước.</summary>
            public static WindowRules For(SmithMode mode) => mode switch
            {
                SmithMode.Careful => new UpgradeRules(mode, SmithJob.Upgrade, Window.Careful, Window.CarefulPrompt),
                SmithMode.Transmute => new UpgradeRules(mode, SmithJob.Transmute, Window.Transmute, Window.TransmutePrompt),
                SmithMode.Split => new UpgradeRules(mode, SmithJob.Split, Window.Split, Window.SplitPrompt),
                SmithMode.Fuse => new FuseRules(mode, Window.Fuse),
                SmithMode.CharmMerge => new CharmRules(mode),
                SmithMode.Reelement => new PairRules(mode, SmithJob.Reelement, Window.Reelement, Window.ReelementPrompt, SmithSpec.ReelementSlots),
                SmithMode.RingMerge => new PairRules(mode, SmithJob.RingMerge, Window.RingMerge, Window.RingMergePrompt),
                SmithMode.SpiritOpen => new SpiritRules(mode, SmithJob.SpiritOpen, Window.SpiritOpen, Window.SpiritOpenPrompt, SmithSpec.SpiritOpenSlots),
                SmithMode.SpiritWash => new SpiritRules(mode, SmithJob.SpiritWash, Window.SpiritWash, Window.SpiritWashPrompt, SmithSpec.SpiritWashSlots),
                SmithMode.SpiritRelease => new SpiritRules(mode, SmithJob.SpiritRelease, Window.SpiritRelease, Window.SpiritReleasePrompt,
                    SmithSpec.SpiritReleaseSlots),
                SmithMode.GearWash => new GearWashRules(mode, SmithJob.GearWash, Window.GearWash, Window.GearWashPrompt, SmithSpec.GearWashSlots),
                SmithMode.Socket => new GearStepRules(mode, SmithJob.Socket, Window.Socket, Window.SocketPrompt),
                SmithMode.StarUp => new GearStepRules(mode, SmithJob.StarUp, Window.StarUp, Window.StarUpPrompt),
                SmithMode.Inlay => new InlayRules(mode),
                SmithMode.Unsocket => new UnsocketRules(mode),
                SmithMode.GemCraft => new GemCraftRules(mode),
                SmithMode.GemFuse => new GemFuseRules(mode),
                _ => new UpgradeRules(mode, SmithJob.Upgrade, Window.Upgrade, Window.UpgradePrompt),
            };
        }

        /// <summary>
        /// <c>sqjf</c>: Nâng cấp [thường] / [cẩn thận], Chuyển hoá, Tách đá. Ô trái là trang bị, lưới 18 ô cho đá và một
        /// bùa (Tách đá không có lưới, Chuyển hoá 1 ô cho vật phẩm Chuyển hoá), Chuyển hoá có thêm đích +0 ở ô phải.
        /// </summary>
        sealed class UpgradeRules : WindowRules
        {
            public UpgradeRules(SmithMode mode, SmithJob job, string title, string prompt)
                : base(mode, job, title, prompt,
                    mode == SmithMode.Split ? 0 : mode == SmithMode.Transmute ? SmithSpec.TransmuteSlots : SmithSpec.UpgradeSlots)
            {
            }

            bool Transmute => Mode == SmithMode.Transmute;
            bool Split => Mode == SmithMode.Split;

            public override bool WantsPreviewAfterResult => Mode == SmithMode.Upgrade || Mode == SmithMode.Careful;
            public override bool TakesWorn => Mode == SmithMode.Upgrade || Mode == SmithMode.Careful;

            SmithError Refuse() => Transmute ? SmithError.TransmuteNeed : SmithError.NotSuitable;

            /// <summary>Nâng cấp [Thường], [Cẩn thận]: không có tab, trang bị (đồ đang mặc đứng đầu), đá, bùa chọn ở bảng của từng ô.</summary>
            public override bool UsesPickers => Mode == SmithMode.Upgrade || Mode == SmithMode.Careful;

            /// <summary>Nâng cấp: trang bị, đá, bùa. Chuyển hoá: trang bị, vật phẩm Chuyển hoá. Tách đá: trang bị đã +1 trở lên.</summary>
            public override bool Accepts(SmithBench b, ItemStack bag)
            {
                int id = bag.ItemId;
                // Cải trang hết hạn và nhẫn Luyện Ngục không lên cấp: chỉ còn tách lấy lại đá, hay làm nguồn Chuyển hoá (cần +1 trở lên).
                if (b.IsGear(bag)) return Split ? bag.Plus > 0 : !bag.Term.Ended && !IsHellRing(id) || Transmute && bag.Plus > 0;
                if (Split) return false;
                if (Transmute) return IsTransmuter(id);
                return ItemKinds.IsStone(id) || IsCharm(id);
            }

            public override SmithError Put(SmithBench b, int slot, ItemStack bag, int qty)
            {
                SmithError error = b.PrepareGridPut(slot, bag);
                if (error != SmithError.None) return error;
                int id = bag.ItemId;
                if (ItemKinds.IsStone(id))
                {
                    if (Split || Transmute) return Refuse();
                    return b.PutStones(slot, bag, qty, SmithError.GridFull);
                }
                if (b.IsEquipment(bag))
                {
                    if (IsHellRing(id) && !Split && !(Transmute && bag.Plus > 0)) return SmithError.NotSuitable;
                    // +0 có lỗ hay sao: không làm nguồn (cần +N), cũng không làm đích (đích không được có lỗ, sao).
                    if (Transmute && bag.Plus == 0 && (bag.Holes > 0 || bag.Stars > 0)) return SmithError.TransmuteGems;
                    if (Transmute && bag.Plus == 0) b.Target = Unit(slot, bag, 1, SmithRole.Stone);
                    else if (Split && bag.Plus == 0) return SmithError.NotUpgraded;
                    else
                    {
                        b.Main = Unit(slot, bag, 1, SmithRole.Stone);
                        b.Preview = null;
                        // Đổi nguồn: đích không còn cùng chỗ mặc hay thấp cấp hơn thì bỏ ra, như bảng chọn đích.
                        if (Transmute && b.Target != null && !b.FitsSource(b.Target.Item)) b.Target = null;
                    }
                    return SmithError.None;
                }
                if (!Split && (Transmute ? IsTransmuter(id) : IsCharm(id)))
                {
                    SmithRole role = Transmute ? SmithRole.Transmuter : SmithRole.Charm;
                    b.Grid.RemoveAll(p => p.Role == role);
                    b.Grid.Add(Unit(slot, bag, role == SmithRole.Charm ? bag.Quantity : 1, role));
                    return SmithError.None;
                }
                return Refuse();
            }

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                int next = 0;
                // Server xếp món trả về theo ô túi: đá tách ra hay món đích có thể đứng trước món ở ô trái.
                MoveTo(r.Items, 0, b.Main);
                if (Transmute) MoveTo(r.Items, 1, b.Target);
                b.Ready = false;
                b.Text = Transmute ? r.Success ? SmithSpec.TransmuteOk : SmithSpec.TransmuteFail : r.Success ? SmithSpec.UpgradeOk : SmithSpec.UpgradeFail;
                if (r.Items.Count > next)
                {
                    SmithPlaced? old = b.Main;
                    b.Main = new SmithPlaced { Slot = r.Items[next].Slot, Item = stack(r.Items[next]), Role = SmithRole.Stone };
                    if (old != null && old.Slot == b.Main.Slot && old.Item.ItemId == b.Main.Item.ItemId && b.Main.Item.Plus > old.Item.Plus)
                        b.MainFlash = (old.Item.Plus, b.Main.Item.Plus);
                    next++;
                }
                if (Transmute && r.Items.Count > next)
                {
                    SmithPlaced? old = b.Target;
                    b.Target = new SmithPlaced { Slot = r.Items[next].Slot, Item = stack(r.Items[next]), Role = SmithRole.Stone };
                    if (old != null && old.Slot == b.Target.Slot && b.Target.Item.Plus > old.Item.Plus) b.TargetFlash = (old.Item.Plus, b.Target.Item.Plus);
                    next++;
                }
                return next;
            }

            /// <summary>Đưa bản ghi cùng ô túi với <paramref name="placed"/> về vị trí <paramref name="at"/>; không có thì giữ thứ tự.</summary>
            static void MoveTo(List<ItemRow> rows, int at, SmithPlaced? placed)
            {
                int i = placed == null ? -1 : rows.FindIndex(row => row.Slot == placed.Slot);
                if (i <= at) return;
                ItemRow row = rows[i];
                rows.RemoveAt(i);
                rows.Insert(at, row);
            }
        }

        /// <summary><c>sqad</c>: Luyện đá. Lưới 24 ô chỉ nhận đá; kết quả giữ cờ sẵn sàng (như <c>bq</c>).</summary>
        sealed class FuseRules : WindowRules
        {
            public FuseRules(SmithMode mode, string title) : base(mode, SmithJob.Fuse, title, Window.FusePrompt, SmithSpec.FuseSlots)
            {
            }

            public override bool IsFuse => true;
            public override bool AsksWhenEmpty => true;

            public override bool Accepts(SmithBench b, ItemStack bag) => ItemKinds.IsStone(bag.ItemId);

            public override SmithError Put(SmithBench b, int slot, ItemStack bag, int qty)
            {
                SmithError error = b.PrepareGridPut(slot, bag);
                if (error != SmithError.None) return error;
                return ItemKinds.IsStone(bag.ItemId) ? b.PutStones(slot, bag, qty, SmithError.FuseGridFull) : SmithError.NotSuitable;
            }

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                b.Text = r.Success ? SmithSpec.FuseOk : SmithSpec.FuseFail;
                return 0;
            }
        }

        /// <summary>
        /// Ghép bùa (project đặt, game-server/docs/rules/smith.md#ghép-bùa): danh sách, mỗi dòng một chồng bùa của túi với số đã đặt, cùng
        /// loại, cùng cấp (Bùa bảo vệ hay Chuyển hoá), tới số bùa nhiều nhất server gửi. Bùa cấp cao nhất và bậc admin tắt thì server từ
        /// chối ở lần hỏi giá. Kết quả hiện lời của server.
        /// </summary>
        sealed class CharmRules : WindowRules
        {
            public CharmRules(SmithMode mode) : base(mode, SmithJob.CharmMerge, Window.CharmMerge, Window.CharmMergePrompt, 0)
            {
            }

            public override bool IsCharmMerge => true;
            public override bool AsksWhenEmpty => true;

            public override bool Accepts(SmithBench b, ItemStack bag) => IsCharm(bag.ItemId) || IsTransmuter(bag.ItemId);

            public override SmithError Put(SmithBench b, int slot, ItemStack bag, int qty)
            {
                if (bag != null && !Accepts(b, bag)) return SmithError.NotSuitable;
                SmithError error = b.PrepareGridPut(slot, bag!);
                if (error != SmithError.None) return error;
                if (b.Grid.Exists(p => p.Item.ItemId != bag!.ItemId)) return SmithError.CharmSameKind;
                return b.PutCharms(slot, bag!, qty);
            }

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                b.Text = string.IsNullOrEmpty(r.Text) ? r.Success ? SmithSpec.FuseOk : SmithSpec.FuseFail : (r.Success ? "|2|" : "|1|") + r.Text;
                b.Ready = false;
                return 0;
            }
        }

        /// <summary>
        /// Cửa sổ Đổi hệ, Ghép Nhẫn của Chế tạo (project đặt, CR1 chưa đặt món lần nào): Đổi hệ (3 ô) nhận 1 trang bị và tối đa 2 chồng
        /// Linh Châu cùng loại (cả chồng; khoá và không khoá dùng chung, server lấy chồng khoá trước), trang bị mới thay trang bị cũ, Linh
        /// Châu khác loại thay hết Linh Châu đã đặt, chồng thứ ba thay chồng đặt trước nhất; Ghép Nhẫn (2 ô) nhận 2 nhẫn Luyện Ngục.
        /// Server kiểm phần còn lại (cùng tầng, độ bền, số Linh Châu) ở lần hỏi giá. Kết quả dùng chung lời của <c>sqad</c> (như Chế tạo,
        /// CraftSpec.Ok/Fail); món đã dùng nên cờ về 0.
        /// </summary>
        class PairRules : WindowRules
        {
            public PairRules(SmithMode mode, SmithJob job, string title, string prompt, int gridSize = SmithSpec.PairSlots)
                : base(mode, job, title, prompt, gridSize)
            {
            }

            public override bool IsPair => true;
            public override bool AsksWhenEmpty => true;

            /// <summary>Đổi hệ: trang bị (trừ cánh, cải trang: không có hệ) và Linh Châu. Ghép Nhẫn: nhẫn Luyện Ngục.</summary>
            public override bool Accepts(SmithBench b, ItemStack bag) => Mode == SmithMode.Reelement
                ? IsLinhChau(bag.ItemId) || b.IsGear(bag) && !b.HasNoElement(bag.ItemId)
                : IsHellRing(bag.ItemId);

            public sealed override SmithError Put(SmithBench b, int slot, ItemStack bag, int qty)
            {
                if (bag == null) return SmithError.ItemChanged;
                if (b.PlacedFrom(slot) > 0) return SmithError.AlreadyPicked;
                b.DropReceived();
                return PutOne(b, slot, bag);
            }

            protected virtual SmithError PutOne(SmithBench b, int slot, ItemStack bag)
            {
                int id = bag.ItemId;
                if (Mode == SmithMode.Reelement)
                {
                    bool stone = IsLinhChau(id);
                    if (!stone && !b.IsEquipment(bag)) return SmithError.NotSuitable;
                    if (stone)
                    {
                        b.Grid.RemoveAll(p => p.Role == SmithRole.Stone && IsLinhChau(p.Item.ItemId) && p.Item.ItemId != id);
                        List<SmithPlaced> stacks = b.Grid.FindAll(p => p.Role == SmithRole.Stone && IsLinhChau(p.Item.ItemId));
                        if (stacks.Count >= SmithSpec.ReelementStacks) b.Grid.Remove(stacks[0]);
                    }
                    else b.Grid.RemoveAll(p => p.Role == SmithRole.Stone && !IsLinhChau(p.Item.ItemId));
                    b.Grid.Add(Unit(slot, bag, stone ? bag.Quantity : 1, SmithRole.Stone));
                    return SmithError.None;
                }
                if (!IsHellRing(id)) return SmithError.NotSuitable;
                if (b.GridUnits >= b.GridSize) return SmithError.Enough;
                b.Grid.Add(Unit(slot, bag, 1, SmithRole.Stone));
                return SmithError.None;
            }

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                b.Text = r.Success ? SmithSpec.FuseOk : SmithSpec.FuseFail;
                b.Ready = false;
                return 0;
            }
        }

        /// <summary>
        /// Linh thú (project đặt): Khai Linh, Tẩy Linh (thú + vật phẩm của việc, thêm Định Linh Phù), Phóng sinh (thú). Mỗi vai một ô,
        /// đặt món cùng vai thì thay món cũ; Tẩy Linh nhận 2 chồng vật phẩm khác mã (Tẩy Linh Phù, Định Linh Phù: server nhận món nào là
        /// gì), chồng thứ ba thay chồng đặt trước nhất. Chồng vật phẩm đặt cả chồng. Kết quả hiện lời của server (có dòng chỉ số vừa mở).
        /// </summary>
        sealed class SpiritRules : PairRules
        {
            public SpiritRules(SmithMode mode, SmithJob job, string title, string prompt, int gridSize) : base(mode, job, title, prompt, gridSize)
            {
            }

            public override bool IsSpirit => true;
            public override bool SyncsPlaced => true;

            /// <summary>Số chồng vật phẩm của Tẩy Linh: Tẩy Linh Phù và Định Linh Phù.</summary>
            const int WashItems = SmithSpec.SpiritWashSlots - 1;

            /// <summary>Thú cưng và đúng vật phẩm của việc: Khai Linh Đan, hay Tẩy Linh Phù và Định Linh Phù.</summary>
            public override bool Accepts(SmithBench b, ItemStack bag) => b.IsPet(bag.ItemId) || Mode switch
            {
                SmithMode.SpiritOpen => bag.ItemId == SmithSpec.SpiritPill,
                SmithMode.SpiritWash => bag.ItemId == SmithSpec.SpiritWashCharm || bag.ItemId == SmithSpec.SpiritKeepCharm,
                _ => false,
            };

            /// <summary>Khai Linh thành công: thú (đã +1) và chồng Khai Linh Đan vẫn ở đúng ô túi, để nguyên trong cửa sổ để nâng tiếp.</summary>
            public override bool KeepsPlaced(SmithResult r) => Mode == SmithMode.SpiritOpen && r.Success;

            /// <summary>
            /// Vai của món: 0 thú cưng, 1 vật phẩm của việc (Khai Linh, Tẩy Linh), −1 không dùng được (trang bị khác, mọi món không phải
            /// thú ở Phóng sinh). Mã Khai Linh Đan / Tẩy Linh Phù do server giữ (<c>smith.spirit.pill/wash</c>, admin sửa được), nên client
            /// nhận mọi vật phẩm ở ô thứ hai và lần hỏi giá trả "Vật phẩm không phù hợp" nếu sai món.
            /// </summary>
            int Role(SmithBench b, int id)
            {
                if (b.IsPet(id)) return 0;
                if (Mode == SmithMode.SpiritRelease || (b._def(id)?.IsEquipment ?? false)) return -1;
                return 1;
            }

            protected override SmithError PutOne(SmithBench b, int slot, ItemStack bag)
            {
                int role = Role(b, bag.ItemId);
                if (role < 0) return SmithError.NotSuitable;
                if (role == 1 && Mode == SmithMode.SpiritWash)
                {
                    b.Grid.RemoveAll(p => p.Role == SmithRole.Stone && p.Item.ItemId == bag.ItemId);
                    List<SmithPlaced> items = b.Grid.FindAll(p => p.Role == SmithRole.Stone && Role(b, p.Item.ItemId) == 1);
                    if (items.Count >= WashItems) b.Grid.Remove(items[0]);
                }
                else b.Grid.RemoveAll(p => p.Role == SmithRole.Stone && Role(b, p.Item.ItemId) == role);
                b.Grid.Add(Unit(slot, bag, role == 0 ? 1 : bag.Quantity, SmithRole.Stone));
                return SmithError.None;
            }

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                base.TakeResult(b, r, stack);
                if (!string.IsNullOrEmpty(r.Text)) b.Text = (r.Success ? "|2|" : "|1|") + r.Text;
                return 0;
            }
        }

        /// <summary>
        /// Tẩy cánh, cải trang (project đặt, game-server/docs/rules/smith.md#tẩy-cánh-cải-trang): 1 cánh hay cải trang và 1 chồng phù tẩy, đặt
        /// món cùng vai thì thay món cũ. Bảng chọn chỉ hiện món dùng được; đặt sai phù thì lần hỏi giá báo. Tẩy xong món và
        /// phù ở lại để tẩy tiếp; chữ là lời của server, có các dòng mới.
        /// </summary>
        sealed class GearWashRules : PairRules
        {
            public GearWashRules(SmithMode mode, SmithJob job, string title, string prompt, int gridSize) : base(mode, job, title, prompt, gridSize)
            {
            }

            public override bool SyncsPlaced => true;
            public override bool KeepsPlaced(SmithResult r) => r.Success;
            public override bool TakesWorn => true;

            static bool Washable(SmithBench b, int id) => b.HasNoElement(id);

            /// <summary>Cánh, cải trang còn hạn, và hai loại phù tẩy.</summary>
            public override bool Accepts(SmithBench b, ItemStack bag) => b.IsEquipment(bag)
                ? Washable(b, bag.ItemId) && !bag.Term.Ended
                : bag.ItemId == SmithSpec.WingWashCharm || bag.ItemId == SmithSpec.CostumeWashCharm;

            protected override SmithError PutOne(SmithBench b, int slot, ItemStack bag)
            {
                bool gear = b.IsEquipment(bag);
                if (gear && !Washable(b, bag.ItemId)) return SmithError.NotSuitable;
                b.Grid.RemoveAll(p => p.Role == SmithRole.Stone && b.IsEquipment(p.Item) == gear);
                b.Grid.Add(Unit(slot, bag, gear ? 1 : bag.Quantity, SmithRole.Stone));
                return SmithError.None;
            }

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                base.TakeResult(b, r, stack);
                if (!string.IsNullOrEmpty(r.Text)) b.Text = (r.Success ? "|2|" : "|1|") + r.Text;
                return 0;
            }
        }
        /// <summary>Lời kết quả: lời server gửi kèm SmithResult, không có thì lời viết sẵn.</summary>
        static string ResultText(SmithResult r, string ok, string fail) => !string.IsNullOrEmpty(r.Text) ? r.Text : r.Success ? ok : fail;

        /// <summary>
        /// Đục lỗ, Nâng sao (docs/remake/bao-thach-plan.md): ô trái là trang bị (6 ô và cánh), lưới là Búa Đục Lỗ / Búa Đục Lỗ Đặc Biệt hay vật
        /// phẩm nâng sao, ô phải là món sau một lần. Số búa, phí, tỉ lệ do server trả ở lời hỏi giá.
        /// </summary>
        sealed class GearStepRules : WindowRules
        {
            public GearStepRules(SmithMode mode, SmithJob job, string title, string prompt) : base(mode, job, title, prompt, SmithSpec.GearStepSlots)
            {
            }

            bool Stars => Mode == SmithMode.StarUp;

            /// <summary>Đọc lại mỗi lần: số lỗ / sao tối đa theo GemRules mới nhất.</summary>
            public override string Prompt => Stars ? Window.StarUpPrompt : Window.SocketPrompt;

            public override bool RequotesOnChange => true;

            bool Material(int id) => Stars ? id == GemSpec.StarStone : GemSpec.IsHammer(id);

            bool Maxed(ItemStack it) => Stars ? it.Stars >= GemSpec.Rules.StarCap : it.Holes >= GemSpec.Rules.HoleCap;

            public override bool ByUnit(int itemId) => Material(itemId);

            /// <summary>Như game gốc: phải đặt cả trang bị và búa / Đá Tăng Sao vào ô thì nút Bắt đầu mới sáng (server không lấy trong túi).</summary>
            public override bool Lit(SmithBench b) => b.Main != null && b.GridUnits > 0 && b.Ready;

            public override bool Nothing(SmithBench b) => b.Main == null || b.GridUnits == 0;

            public override bool Accepts(SmithBench b, ItemStack bag) => b.IsGemGear(bag) ? !Maxed(bag) : Material(bag.ItemId);

            public override SmithError Put(SmithBench b, int slot, ItemStack bag, int qty)
            {
                SmithError error = b.PrepareGridPut(slot, bag);
                if (error != SmithError.None) return error;
                if (b.IsGemGear(bag))
                {
                    if (Maxed(bag)) return Stars ? SmithError.StarsFull : SmithError.HolesFull;
                    b.Main = Unit(slot, bag, 1, SmithRole.Stone);
                    b.Preview = null;
                    return SmithError.None;
                }
                return Material(bag.ItemId) ? b.PutStones(slot, bag, qty, SmithError.GridFull) : SmithError.NotSuitable;
            }

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                b.Ready = false;
                b.Text = Stars ? ResultText(r, SmithSpec.StarUpOk, SmithSpec.StarUpFail) : ResultText(r, SmithSpec.SocketOk, SmithSpec.SocketFail);
                if (r.Items.Count == 0) return 0;
                b.Main = new SmithPlaced { Slot = r.Items[0].Slot, Item = stack(r.Items[0]), Role = SmithRole.Stone };
                return 1;
            }
        }

        /// <summary>
        /// Khảm bảo thạch: ô trái là trang bị đã đục lỗ, ô phải là một viên đá (còn lỗ trống; trùng loại với viên đã khảm chỉ bị chặn khi
        /// <see cref="GemRules.AllowSameKind"/> tắt). Bắt đầu khảm vào lỗ trống đầu tiên. Gỡ đá là cửa sổ riêng (<see cref="UnsocketRules"/>).
        /// </summary>
        sealed class InlayRules : WindowRules
        {
            public InlayRules(SmithMode mode) : base(mode, SmithJob.Inlay, Window.Inlay, Window.InlayPrompt, 1)
            {
            }

            public override bool RequotesOnChange => true;
            /// <summary>Đá đặt từng viên: bảng chọn vẫn hiện phần còn lại của chồng.</summary>
            public override bool ByUnit(int itemId) => GemSpec.IsGem(itemId);
            public override string StartText => SmithSpec.Gem.Inlay;
            public override bool Lit(SmithBench b) => b.Main != null && b.Target != null && b.Ready;
            public override bool Nothing(SmithBench b) => b.Main == null || b.Target == null;

            public override bool Accepts(SmithBench b, ItemStack bag) => b.IsGemGear(bag) ? bag.Holes > 0 : GemSpec.IsGem(bag.ItemId);

            public override SmithError Put(SmithBench b, int slot, ItemStack bag, int qty)
            {
                SmithError error = b.PrepareGridPut(slot, bag);
                if (error != SmithError.None) return error;
                if (b.IsGemGear(bag))
                {
                    if (bag.Holes == 0) return SmithError.NoHoles;
                    b.Main = Unit(slot, bag, 1, SmithRole.Stone);
                    if (b.Target != null && Refuse(bag, b.Target.Item) != SmithError.None) b.Target = null;
                    return SmithError.None;
                }
                if (!GemSpec.IsGem(bag.ItemId)) return SmithError.NotSuitable;
                if (b.Main == null) return SmithError.GearFirst;
                error = Refuse(b.Main.Item, bag);
                if (error != SmithError.None) return error;
                b.Target = Unit(slot, bag, 1, SmithRole.Stone);
                return SmithError.None;
            }

            /// <summary>Viên <paramref name="gem"/> khảm được vào <paramref name="gear"/> không.</summary>
            static SmithError Refuse(ItemStack gear, ItemStack gem)
            {
                if (GemSpec.FirstFreeHole(gear) < 0) return SmithError.SocketsFull;
                return !GemSpec.Rules.AllowSameKind && GemSpec.HasKind(gear, GemSpec.KindOf(gem.ItemId)) ? SmithError.GemSameKind : SmithError.None;
            }

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                b.Ready = false;
                b.Text = ResultText(r, SmithSpec.InlayOk, SmithSpec.InlayFail);
                b.Target = null;
                if (r.Items.Count == 0) return 0;
                b.Main = new SmithPlaced { Slot = r.Items[0].Slot, Item = stack(r.Items[0]), Role = SmithRole.Stone };
                return 1;
            }
        }

        /// <summary>
        /// Gỡ bảo thạch (chủ game 27/12: tách khỏi Khảm): ô trái là trang bị đã khảm đá, chạm một viên trong bảng lỗ để chọn (đặt món thì chọn sẵn
        /// viên đầu), ô phải là viên sẽ nhận lại. Server báo giá (Kim theo cấp đá) như các việc bảo thạch khác; viên gỡ ra luôn khoá giao dịch.
        /// </summary>
        sealed class UnsocketRules : WindowRules
        {
            public UnsocketRules(SmithMode mode) : base(mode, SmithJob.Unsocket, Window.Unsocket, Window.UnsocketPrompt, 1)
            {
            }

            public override bool RequotesOnChange => true;
            public override string StartText => SmithSpec.Gem.Remove;
            public override bool Lit(SmithBench b) => b.ChosenGem.Filled && b.Ready;
            public override bool Nothing(SmithBench b) => !b.ChosenGem.Filled;

            public override bool Accepts(SmithBench b, ItemStack bag) => b.IsGemGear(bag) && GemSpec.Filled(bag) > 0;

            public override SmithError Put(SmithBench b, int slot, ItemStack bag, int qty)
            {
                SmithError error = b.PrepareGridPut(slot, bag);
                if (error != SmithError.None) return error;
                if (!b.IsGemGear(bag)) return SmithError.NotSuitable;
                int first = FirstGem(bag);
                if (first < 0) return SmithError.NoGems;
                b.Main = Unit(slot, bag, 1, SmithRole.Stone);
                b.Hole = first;
                return SmithError.None;
            }

            static int FirstGem(ItemStack gear)
            {
                for (int i = 0; i < gear.Holes; i++)
                    if (GemSpec.At(gear, i).Filled) return i;
                return -1;
            }

            /// <summary>Món về ô trái (bản sau khi gỡ), viên nhận lại vào ô phải; chưa chọn viên kế tiếp để không bấm nhầm gỡ tiếp.</summary>
            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                b.Ready = false;
                b.Text = ResultText(r, SmithSpec.UnsocketOk, SmithSpec.UnsocketFail);
                b.Hole = -1;
                if (r.Items.Count == 0) return 0;
                b.Main = new SmithPlaced { Slot = r.Items[0].Slot, Item = stack(r.Items[0]), Role = SmithRole.Stone };
                return 1;
            }
        }

        /// <summary>
        /// Chế Tạo Bảo Thạch: không đặt món; người chơi chọn cấp và loại nguyên liệu (khoá / không khoá), server trả số Huyết Thạch, Kim Thạch,
        /// Xu cần và cờ sẵn sàng. Kết quả là một viên ngẫu nhiên trong 10 loại, hiện ở ô kết quả.
        /// </summary>
        sealed class GemCraftRules : WindowRules
        {
            public GemCraftRules(SmithMode mode) : base(mode, SmithJob.GemCraft, Window.GemCraft, Window.GemCraftPrompt, 0)
            {
            }

            public override bool RequotesOnChange => true;
            public override string StartText => SmithSpec.Gem.Craft;
            public override bool AsksWhenEmpty => true;
            public override bool Lit(SmithBench b) => b.Ready;
            public override bool Nothing(SmithBench b) => false;

            public override bool Accepts(SmithBench b, ItemStack bag) => GemSpec.IsCraftStone(bag.ItemId);

            public override SmithError Put(SmithBench b, int slot, ItemStack bag, int qty) => SmithError.NotSuitable;

            public override bool AsksAfterResult => true;

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                b.Text = ResultText(r, SmithSpec.GemCraftOk, SmithSpec.GemCraftFail);
                b.Ready = false; // nguyên liệu đã trừ: chờ lần hỏi lại sau kết quả
                return 0;
            }
        }

        /// <summary>Dung hợp bảo thạch: 2–4 viên cùng loại, cùng cấp (đặt từng viên); tỉ lệ, viên còn lại khi thất bại do server trả.</summary>
        sealed class GemFuseRules : WindowRules
        {
            public GemFuseRules(SmithMode mode) : base(mode, SmithJob.GemFuse, Window.GemFuse, Window.GemFusePrompt, GemSpec.FuseSlots)
            {
            }

            public override bool RequotesOnChange => true;
            public override string StartText => SmithSpec.Gem.Fuse;
            public override bool ByUnit(int itemId) => GemSpec.IsGem(itemId);
            public override bool Lit(SmithBench b) => b.GridUnits >= MinFuse && b.Ready;
            public override bool Nothing(SmithBench b) => b.GridUnits < MinFuse; // dưới 2 viên: bấm không làm gì, như nút đang tắt

            const int MinFuse = 2;

            public override bool Accepts(SmithBench b, ItemStack bag) => GemSpec.IsGem(bag.ItemId);

            public override SmithError Put(SmithBench b, int slot, ItemStack bag, int qty)
            {
                SmithError error = b.PrepareGridPut(slot, bag);
                if (error != SmithError.None) return error;
                if (!GemSpec.IsGem(bag.ItemId)) return SmithError.NotSuitable;
                if (bag.Plus >= GemSpec.Rules.MaxLevel) return SmithError.GemMaxLevel;
                SmithPlaced? first = b.Grid.Find(p => p.Role == SmithRole.Stone);
                if (first != null && (first.Item.ItemId != bag.ItemId || first.Item.Plus != bag.Plus)) return SmithError.FuseSameGem;
                return b.PutStones(slot, bag, qty, SmithError.GridFull);
            }

            public override int TakeResult(SmithBench b, SmithResult r, Func<ItemRow, ItemStack> stack)
            {
                b.Text = ResultText(r, SmithSpec.GemFuseOk, SmithSpec.GemFuseFail);
                b.Ready = false; // viên đã dùng: chờ báo giá của lần đặt tới
                return 0;
            }
        }
    }
}
