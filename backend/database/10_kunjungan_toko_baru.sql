-- ============================================================
-- 10 — Kunjungan toko baru
--
-- Sales mengunjungi toko yang belum ada di tbl_toko. Data toko diisi
-- manual (nama toko, pemilik, alamat) TANPA latitude/longitude, lalu
-- diverifikasi wajah + foto bersama toko. Setelah HR menyetujui,
-- data disalin ke tbl_toko_baru_dikunjungi sebagai katalog toko baru.
--
-- Aman dijalankan berulang.
-- ============================================================

SET NAMES utf8mb4;

-- Kunjungan ke toko baru. Paralel dengan tbl_kunjungan, terkait lewat
-- id_sales. Kolom id_kunjungan opsional untuk tautan masa depan bila
-- alur ini digabung dengan pencatatan kunjungan biasa.
CREATE TABLE IF NOT EXISTS tbl_kunjungan_toko_baru (
    id_kunjungan_baru INT AUTO_INCREMENT PRIMARY KEY,
    id_sales INT NOT NULL,
    id_kunjungan INT NULL,
    nama_toko VARCHAR(255) NOT NULL,
    nama_pemilik VARCHAR(150) NULL,
    alamat TEXT NULL,
    hasil_kunjungan VARCHAR(255) NULL,
    catatan TEXT NULL,
    foto_bukti VARCHAR(255) NULL,
    skor_wajah DECIMAL(5,2) NULL,
    status ENUM('Pending', 'Approved', 'Rejected') NOT NULL DEFAULT 'Pending',
    id_hr_approver INT NULL,
    catatan_hr TEXT NULL,
    waktu_kunjungan DATETIME NOT NULL,
    direview_pada DATETIME NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_ktb_sales FOREIGN KEY (id_sales) REFERENCES tbl_sales(id_sales) ON DELETE CASCADE,
    CONSTRAINT fk_ktb_hr FOREIGN KEY (id_hr_approver) REFERENCES tbl_hr(id_hr) ON DELETE SET NULL,
    INDEX idx_ktb_sales (id_sales),
    INDEX idx_ktb_status (status),
    INDEX idx_ktb_waktu (waktu_kunjungan),
    INDEX idx_ktb_kunjungan (id_kunjungan)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Katalog toko baru yang sudah dikunjungi dan disetujui HR.
-- Satu kunjungan toko baru hanya boleh menghasilkan satu baris katalog
-- (UNIQUE id_kunjungan_baru), sehingga approve berulang tidak menggandakan.
CREATE TABLE IF NOT EXISTS tbl_toko_baru_dikunjungi (
    id_toko_baru INT AUTO_INCREMENT PRIMARY KEY,
    id_kunjungan_baru INT NOT NULL,
    id_sales INT NOT NULL,
    nama_toko VARCHAR(255) NOT NULL,
    nama_pemilik VARCHAR(150) NULL,
    alamat TEXT NULL,
    hasil_kunjungan VARCHAR(255) NULL,
    foto_bukti VARCHAR(255) NULL,
    id_hr_approver INT NULL,
    disetujui_pada DATETIME NOT NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY uk_tb_kunjungan (id_kunjungan_baru),
    CONSTRAINT fk_tb_ktb FOREIGN KEY (id_kunjungan_baru) REFERENCES tbl_kunjungan_toko_baru(id_kunjungan_baru) ON DELETE CASCADE,
    CONSTRAINT fk_tb_sales FOREIGN KEY (id_sales) REFERENCES tbl_sales(id_sales) ON DELETE CASCADE,
    CONSTRAINT fk_tb_hr FOREIGN KEY (id_hr_approver) REFERENCES tbl_hr(id_hr) ON DELETE SET NULL,
    INDEX idx_tb_nama (nama_toko)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
