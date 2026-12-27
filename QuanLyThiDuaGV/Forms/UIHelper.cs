using System;
using System.Drawing;
using System.Windows.Forms;

namespace QLThiDuaGiaoVien.Forms
{
    /// <summary>
    /// Lớp tiện ích hỗ trợ tạo giao diện WinForms nhanh gọn, đồng bộ và chuyên nghiệp.
    /// </summary>
    public static class UIHelper
    {
        /// <summary>
        /// Tạo nút bấm (Button) chuẩn phẳng hiện đại kèm hiệu ứng sáng màu khi di chuột và gắn sự kiện Click.
        /// </summary>
        public static Button CreateButton(string text, Color bg, Point location, Size size, EventHandler onClick)
        {
            var btn = new Button
            {
                Text = text,
                Location = location,
                Size = size,
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            // Hiệu ứng màu khi rê chuột nhẹ nhàng, nổi bật
            btn.MouseEnter += (s, e) => btn.BackColor = ControlPaint.Light(bg, 0.15f);
            btn.MouseLeave += (s, e) => btn.BackColor = bg;
            btn.Click += onClick;
            return btn;
        }

        /// <summary>
        /// Tạo bảng dữ liệu (DataGridView) chỉ đọc, tự giãn cột và định dạng sẵn màu sắc hàng xen kẽ.
        /// </summary>
        public static DataGridView CreateDataGridView(Color selectionColor)
        {
            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, // Tự co giãn các cột lấp đầy chiều ngang bảng
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, // Chọn cả dòng khi click vào 1 ô
                MultiSelect = false,                                     // Chỉ cho phép chọn 1 dòng mỗi lần
                ReadOnly = true,                                         // Không cho sửa trực tiếp trên lưới
                AllowUserToAddRows = false,                              // Ẩn dòng trống cuối bảng
                RowHeadersVisible = false,                               // Ẩn cột mũi tên đầu dòng
                EnableHeadersVisualStyles = false,                       // Cho phép tùy biến màu nền tiêu đề cột
                GridColor = Color.FromArgb(213, 231, 235),
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersHeight = 36
            };

            // Hàng xen kẽ màu trắng xanh băng nhẹ dịu mắt
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(242, 249, 251);
            dgv.DefaultCellStyle.SelectionBackColor = selectionColor;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            dgv.DefaultCellStyle.Padding = new Padding(4, 2, 4, 2);

            // Tiêu đề cột mang sắc xanh ngọc lam hiện đại
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(14, 116, 144); // Xanh ngọc lam
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 4, 4, 4);
            dgv.RowTemplate.Height = 32;

            // Định dạng cột STT khi nạp dữ liệu xong
            dgv.DataBindingComplete += (s, e) =>
            {
                try
                {
                    if (dgv.Columns.Contains("STT") && dgv.Columns["STT"] != null)
                    {
                        dgv.Columns["STT"]!.Width = 60;
                        if (dgv.Columns["STT"]!.DefaultCellStyle != null)
                        {
                            dgv.Columns["STT"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                            dgv.Columns["STT"]!.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                            dgv.Columns["STT"]!.DefaultCellStyle.ForeColor = Color.FromArgb(14, 116, 144);
                        }
                        if (dgv.Columns["STT"]!.HeaderCell != null)
                        {
                            var headerStyle = new DataGridViewCellStyle(dgv.ColumnHeadersDefaultCellStyle)
                            {
                                Alignment = DataGridViewContentAlignment.MiddleCenter
                            };
                            dgv.Columns["STT"]!.HeaderCell.Style = headerStyle;
                        }
                    }
                }
                catch
                {
                    // Bỏ qua tránh làm gián đoạn hiển thị
                }
            };

            return dgv;
        }

        /// <summary>
        /// Tạo thanh tiêu đề (Header) đặt ở trên cùng của mỗi Form con kèm viền vàng phía dưới.
        /// </summary>
        public static Panel CreateHeader(string title, Color bg)
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = bg };

            // Nhãn tiêu đề chính kèm hoa cỏ sinh động
            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };

            // Dải viền đáy màu vàng huy chương ấm áp
            var ribbon = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 4,
                BackColor = Color.FromArgb(245, 158, 11)
            };

            panel.Controls.Add(lblTitle);
            panel.Controls.Add(ribbon);
            return panel;
        }

        // Các hàm hiển thị hộp thoại thông báo, cảnh báo, báo lỗi và xác nhận Yes/No dùng chung toàn hệ thống
        public static void MsgSuccess(string msg) => MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        public static void MsgWarn(string msg) => MessageBox.Show(msg, "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        public static void MsgError(string msg) => MessageBox.Show(msg, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        public static bool Confirm(string msg, string title = "Xác nhận") =>
            MessageBox.Show(msg, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }
}
