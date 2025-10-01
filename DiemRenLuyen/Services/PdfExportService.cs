using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using DiemRenLuyen.Models.ViewModel;

namespace DiemRenLuyen.Services
{
    public class PdfExportService
    {
        public static byte[] ExportThongKeToPdf(List<ThongKeSinhVienViewModel> danhSach)
        {
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);

                    // Tiêu đề đầu trang
                    page.Header()
                        .Text("BÁO CÁO THỐNG KÊ ĐIỂM RÈN LUYỆN SINH VIÊN")
                        .FontSize(18)
                        .Bold()
                        .AlignCenter();

                    // Bảng dữ liệu
                    page.Content()
                        .Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(1);  // Mã SV
                                columns.RelativeColumn(2);  // Họ tên
                                columns.RelativeColumn(1);  // Lớp
                                columns.RelativeColumn(1);  // Khoa
                                columns.RelativeColumn(1);  // Điểm
                                columns.RelativeColumn(1);  // Trạng thái
                                columns.RelativeColumn(1);  // Đợt đánh giá
                            });


                            // Dòng tiêu đề
                            table.Cell().Element(CellStyle).Text("Mã SV").Bold();
                            table.Cell().Element(CellStyle).Text("Họ tên").Bold();
                            table.Cell().Element(CellStyle).Text("Lớp").Bold();
                            table.Cell().Element(CellStyle).Text("Khoa").Bold();
                            table.Cell().Element(CellStyle).Text("Điểm").Bold();
                            table.Cell().Element(CellStyle).Text("Trạng thái").Bold();
                            table.Cell().Element(CellStyle).Text("Đợt đánh giá").Bold();

                            // Dòng dữ liệu
                            foreach (var sv in danhSach)
                            {
                                table.Cell().Element(CellStyle).Text(sv.MaSV);
                                table.Cell().Element(CellStyle).Text(sv.HoTen);
                                table.Cell().Element(CellStyle).Text(sv.TenLop);
                                table.Cell().Element(CellStyle).Text(sv.TenKhoa);
                                table.Cell().Element(CellStyle).Text($"{sv.Diem:0.00}");
                                table.Cell().Element(CellStyle).Text(sv.TrangThai);
                                table.Cell().Element(CellStyle).Text(sv.DotDanhGia);
                            }

                            // Style cho mỗi ô
                            static IContainer CellStyle(IContainer container)
                            {
                                return container
                                    .PaddingVertical(4)
                                    .PaddingHorizontal(6)
                                    .BorderBottom(1)
                                    .BorderColor(Colors.Grey.Lighten2);
                            }
                        });

                    // Footer có số trang
                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Trang ");
                            x.CurrentPageNumber();
                            x.Span(" / ");
                            x.TotalPages();
                        });
                });
            });

            return document.GeneratePdf();
        }

        public static byte[] ExportThongKeLopToPdf(List<ThongKeLopViewModel> danhSach)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);

                    page.Header().Text("THỐNG KÊ ĐIỂM RÈN LUYỆN THEO LỚP")
                        .FontSize(18).Bold().AlignCenter();

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2); // Tên khoa
                            columns.RelativeColumn(2); // Tên lớp
                            columns.RelativeColumn(1); // Số lượng
                            columns.RelativeColumn(1); // Điểm TB
                        });

                        table.Cell().Element(CellStyle).Text("Khoa").Bold();
                        table.Cell().Element(CellStyle).Text("Lớp").Bold();
                        table.Cell().Element(CellStyle).Text("Số SV").Bold();
                        table.Cell().Element(CellStyle).Text("Điểm TB").Bold();

                        foreach (var item in danhSach)
                        {
                            table.Cell().Element(CellStyle).Text(item.TenKhoa);
                            table.Cell().Element(CellStyle).Text(item.TenLop);
                            table.Cell().Element(CellStyle).Text(item.SoLuong.ToString());
                            table.Cell().Element(CellStyle).Text($"{item.DiemTB:0.00}");
                        }

                        static IContainer CellStyle(IContainer container) => container
                            .PaddingVertical(4)
                            .PaddingHorizontal(6)
                            .BorderBottom(1)
                            .BorderColor(Colors.Grey.Lighten2);
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Trang ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }


        public static byte[] ExportThongKeToanTruongToPdf(ThongKeToanTruongViewModel thongKe)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);

                    // Tiêu đề
                    page.Header().Text("📊 THỐNG KÊ TỔNG HỢP TOÀN TRƯỜNG")
                        .FontSize(18).Bold().FontColor(Colors.Blue.Darken2).AlignCenter();

                    page.Content().Column(col =>
                    {
                        // Đợt đánh giá
                        col.Item().Text($"Đợt đánh giá: {thongKe.DotDanhGia}")
                            .FontSize(14).Bold().FontColor(Colors.Indigo.Medium);
                        col.Item().Text($"Tổng số sinh viên: {thongKe.TongSoSinhVien}");
                        col.Item().Text($"Điểm trung bình: {thongKe.DiemTrungBinh:0.00}");

                        col.Item().PaddingTop(15).Text("📈 Phân bố theo xếp loại").Bold().FontSize(14);

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2); // Xếp loại
                                columns.RelativeColumn(1); // Số lượng
                            });

                            // Tiêu đề
                            table.Header(header =>
                            {
                                header.Cell().Element(CellStyle).Text("Xếp loại").Bold();
                                header.Cell().Element(CellStyle).Text("Số lượng").Bold();
                            });

                            // Dữ liệu xếp loại
                            table.Cell().Element(CellStyle).Text("Xuất sắc (≥ 90)");
                            table.Cell().Element(CellStyle).Text(thongKe.XuatSac.ToString());

                            table.Cell().Element(CellStyle).Text("Tốt (80 - 89)");
                            table.Cell().Element(CellStyle).Text(thongKe.Tot.ToString());

                            table.Cell().Element(CellStyle).Text("Khá (65 - 79)");
                            table.Cell().Element(CellStyle).Text(thongKe.Kha.ToString());

                            table.Cell().Element(CellStyle).Text("Trung bình (50 - 64)");
                            table.Cell().Element(CellStyle).Text(thongKe.TrungBinh.ToString());

                            table.Cell().Element(CellStyle).Text("Yếu (< 50)");
                            table.Cell().Element(CellStyle).Text(thongKe.Yeu.ToString());

                            static IContainer CellStyle(IContainer container) => container
                                .PaddingVertical(4)
                                .PaddingHorizontal(6)
                                .BorderBottom(1)
                                .BorderColor(Colors.Grey.Lighten2);
                        });
                    });

                    // Footer - Trang số
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Trang ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}
