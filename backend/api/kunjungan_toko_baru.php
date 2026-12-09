<?php
/**
 * kunjungan_toko_baru.php — kunjungan ke toko yang belum ada di master data.
 *
 * GET  ?status=Pending&tanggal=2026-12-09&periode=2026-12&id_sales=3&id_kunjungan_baru=7
 *      Sales: hanya miliknya. HR: semua.
 *
 * POST (Sales) membuat kunjungan toko baru:
 * {
 *   "action": "create",
 *   "nama_toko": "Toko Sumber Rejeki",
 *   "nama_pemilik": "Pak Budi",
 *   "alamat": "Jl. Raya No. 10",
 *   "hasil_kunjungan": "Penawaran produk",
 *   "catatan": "...",                  <- opsional
 *   "foto_bukti": "uploads/kunjungan_1_....jpg",
 *   "skor_wajah": 0.91
 * }
 *
 * POST (HR) menyetujui / menolak:
 * {
 *   "action": "approve",               <- "approve" | "reject"
 *   "id_kunjungan_baru": 7,
 *   "catatan": "Disetujui."            <- wajib untuk reject
 * }
 */

declare(strict_types=1);

require_once __DIR__ . '/auth.php';

/**
 * Pastikan kedua tabel tersedia, supaya hosting yang belum menjalankan
 * migration tetap bisa memakai fitur ini. Aman dipanggil berulang.
 */
function pastikanTabelTokoBaru(PDO $pdo): void
{
    $pdo->exec(
        "CREATE TABLE IF NOT EXISTS tbl_kunjungan_toko_baru (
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
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4"
    );

    $pdo->exec(
        "CREATE TABLE IF NOT EXISTS tbl_toko_baru_dikunjungi (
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
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4"
    );
}

/** Panjang teks aman (UTF-8 bila tersedia). */
function panjangTeks(string $teks): int
{
    return function_exists('mb_strlen') ? (int)mb_strlen($teks, 'UTF-8') : strlen($teks);
}

/** Ambil satu baris kunjungan toko baru beserta data sales. */
function ambilKunjunganBaru(PDO $pdo, int $id): ?array
{
    $stmt = $pdo->prepare(
        "SELECT
            k.id_kunjungan_baru, k.id_sales, s.nomor_sales, p.nama AS nama_sales,
            k.nama_toko, k.nama_pemilik, k.alamat, k.hasil_kunjungan, k.catatan,
            k.foto_bukti, k.skor_wajah, k.status, k.id_hr_approver, k.catatan_hr,
            k.waktu_kunjungan, k.direview_pada, k.created_at
         FROM tbl_kunjungan_toko_baru k
         JOIN tbl_sales s ON s.id_sales = k.id_sales
         JOIN tbl_pengguna p ON p.id_pengguna = s.id_pengguna
         WHERE k.id_kunjungan_baru = ?
         LIMIT 1"
    );
    $stmt->execute([$id]);
    $row = $stmt->fetch();
    if (!$row) {
        return null;
    }

    $row['id_kunjungan_baru'] = (int)$row['id_kunjungan_baru'];
    $row['id_sales'] = (int)$row['id_sales'];
    $row['id_hr_approver'] = $row['id_hr_approver'] !== null ? (int)$row['id_hr_approver'] : null;
    $row['skor_wajah'] = $row['skor_wajah'] !== null ? (float)$row['skor_wajah'] : null;

    return $row;
}

$pengguna = wajibLogin($pdo);
$role = (string)$pengguna['role'];
$method = strtoupper($_SERVER['REQUEST_METHOD'] ?? 'GET');

pastikanTabelTokoBaru($pdo);

/* ============================================================
 * GET — daftar kunjungan toko baru
 * ============================================================ */
if ($method === 'GET') {
    $where = [];
    $params = [];

    if (strcasecmp($role, 'Sales') === 0) {
        if ($pengguna['id_sales'] === null) {
            gagal('Profil sales tidak ditemukan untuk akun ini.', 'SALES_PROFILE_NOT_FOUND', 400);
        }
        $where[] = 'k.id_sales = ?';
        $params[] = (int)$pengguna['id_sales'];
    } elseif (!empty($_GET['id_sales'])) {
        $where[] = 'k.id_sales = ?';
        $params[] = (int)$_GET['id_sales'];
    }

    if (!empty($_GET['status'])) {
        $where[] = 'k.status = ?';
        $params[] = (string)$_GET['status'];
    }

    if (!empty($_GET['tanggal'])) {
        $where[] = 'DATE(k.waktu_kunjungan) = ?';
        $params[] = (string)$_GET['tanggal'];
    }

    if (!empty($_GET['periode'])) {
        $where[] = "DATE_FORMAT(k.waktu_kunjungan, '%Y-%m') = ?";
        $params[] = (string)$_GET['periode'];
    }

    if (!empty($_GET['id_kunjungan_baru'])) {
        $where[] = 'k.id_kunjungan_baru = ?';
        $params[] = (int)$_GET['id_kunjungan_baru'];
    }

    $sql = "SELECT
                k.id_kunjungan_baru, k.id_sales, s.nomor_sales, p.nama AS nama_sales,
                k.nama_toko, k.nama_pemilik, k.alamat, k.hasil_kunjungan, k.catatan,
                k.foto_bukti, k.skor_wajah, k.status, k.id_hr_approver, k.catatan_hr,
                k.waktu_kunjungan, k.direview_pada, k.created_at
            FROM tbl_kunjungan_toko_baru k
            JOIN tbl_sales s ON s.id_sales = k.id_sales
            JOIN tbl_pengguna p ON p.id_pengguna = s.id_pengguna";

    if ($where) {
        $sql .= ' WHERE ' . implode(' AND ', $where);
    }
    $sql .= ' ORDER BY k.created_at DESC, k.id_kunjungan_baru DESC LIMIT 500';

    $stmt = $pdo->prepare($sql);
    $stmt->execute($params);
    $rows = $stmt->fetchAll();

    foreach ($rows as &$row) {
        $row['id_kunjungan_baru'] = (int)$row['id_kunjungan_baru'];
        $row['id_sales'] = (int)$row['id_sales'];
        $row['id_hr_approver'] = $row['id_hr_approver'] !== null ? (int)$row['id_hr_approver'] : null;
        $row['skor_wajah'] = $row['skor_wajah'] !== null ? (float)$row['skor_wajah'] : null;
    }
    unset($row);

    sukses($rows, 'Data kunjungan toko baru.');
}

/* ============================================================
 * POST — buat (Sales) / approve-reject (HR)
 * ============================================================ */
wajibMethod('POST');
$data = inputJson();
$action = strtolower((string)(ambil($data, 'action') ?? 'create'));

if ($action === 'approve' || $action === 'reject') {
    wajibRole($pengguna, 'HR');

    if ($pengguna['id_hr'] === null) {
        gagal('Profil HR tidak ditemukan untuk akun ini.', 'HR_PROFILE_NOT_FOUND', 400);
    }

    $idKunjunganBaru = (int)(ambil($data, 'id_kunjungan_baru', 0));
    $catatan = ambil($data, 'catatan');
    $catatan = is_string($catatan) ? trim($catatan) : $catatan;

    if ($idKunjunganBaru <= 0) {
        gagal('id_kunjungan_baru wajib diisi.', 'MISSING_ID_KUNJUNGAN_BARU', 400);
    }

    if ($action === 'reject' && ($catatan === null || $catatan === '')) {
        gagal('Alasan penolakan wajib diisi.', 'MISSING_ALASAN', 400);
    }

    $statusBaru = $action === 'approve' ? 'Approved' : 'Rejected';

    try {
        $pdo->beginTransaction();

        $stmt = $pdo->prepare(
            'SELECT * FROM tbl_kunjungan_toko_baru WHERE id_kunjungan_baru = ? LIMIT 1 FOR UPDATE'
        );
        $stmt->execute([$idKunjunganBaru]);
        $kunjungan = $stmt->fetch();

        if (!$kunjungan) {
            $pdo->rollBack();
            gagal('Kunjungan toko baru tidak ditemukan.', 'KUNJUNGAN_BARU_NOT_FOUND', 404);
        }

        if (strcasecmp((string)$kunjungan['status'], 'Pending') !== 0) {
            $pdo->rollBack();
            gagal(
                'Kunjungan ini sudah direview (' . (string)$kunjungan['status'] . ').',
                'ALREADY_REVIEWED',
                409
            );
        }

        $stmt = $pdo->prepare(
            'UPDATE tbl_kunjungan_toko_baru
             SET status = ?, id_hr_approver = ?, catatan_hr = ?, direview_pada = NOW()
             WHERE id_kunjungan_baru = ?'
        );
        $stmt->execute([
            $statusBaru,
            (int)$pengguna['id_hr'],
            $catatan !== null && $catatan !== '' ? (string)$catatan : null,
            $idKunjunganBaru,
        ]);

        // Saat disetujui, salin ke katalog toko baru yang dikunjungi.
        if ($action === 'approve') {
            $stmt = $pdo->prepare(
                "INSERT INTO tbl_toko_baru_dikunjungi
                    (id_kunjungan_baru, id_sales, nama_toko, nama_pemilik, alamat,
                     hasil_kunjungan, foto_bukti, id_hr_approver, disetujui_pada)
                 VALUES (?, ?, ?, ?, ?, ?, ?, ?, NOW())
                 ON DUPLICATE KEY UPDATE
                    nama_toko = VALUES(nama_toko),
                    nama_pemilik = VALUES(nama_pemilik),
                    alamat = VALUES(alamat),
                    hasil_kunjungan = VALUES(hasil_kunjungan),
                    foto_bukti = VALUES(foto_bukti),
                    id_hr_approver = VALUES(id_hr_approver),
                    disetujui_pada = VALUES(disetujui_pada)"
            );
            $stmt->execute([
                $idKunjunganBaru,
                (int)$kunjungan['id_sales'],
                (string)$kunjungan['nama_toko'],
                $kunjungan['nama_pemilik'] !== null ? (string)$kunjungan['nama_pemilik'] : null,
                $kunjungan['alamat'] !== null ? (string)$kunjungan['alamat'] : null,
                $kunjungan['hasil_kunjungan'] !== null ? (string)$kunjungan['hasil_kunjungan'] : null,
                $kunjungan['foto_bukti'] !== null ? (string)$kunjungan['foto_bukti'] : null,
                (int)$pengguna['id_hr'],
            ]);
        }

        $pdo->commit();
    } catch (PDOException $e) {
        if ($pdo->inTransaction()) {
            $pdo->rollBack();
        }
        error_log('[kunjungan_toko_baru:' . $action . '] ' . $e->getMessage());
        gagal('Gagal memproses persetujuan.', 'APPROVAL_FAILED', 500);
    }

    $baris = ambilKunjunganBaru($pdo, $idKunjunganBaru);

    sukses(
        $baris,
        $action === 'approve'
            ? 'Kunjungan toko baru disetujui.'
            : 'Kunjungan toko baru ditolak.'
    );
}

// Default: Sales membuat kunjungan toko baru.
wajibRole($pengguna, 'Sales');

if ($pengguna['id_sales'] === null) {
    gagal('Profil sales tidak ditemukan untuk akun ini.', 'SALES_PROFILE_NOT_FOUND', 400);
}

$namaToko = (string)(ambil($data, 'nama_toko') ?? '');
$namaPemilik = trim((string)(ambil($data, 'nama_pemilik') ?? ''));
$alamat = (string)(ambil($data, 'alamat') ?? '');
$hasilKunjungan = (string)(ambil($data, 'hasil_kunjungan') ?? '');
$catatan = trim((string)(ambil($data, 'catatan') ?? ''));
$fotoBukti = (string)(ambil($data, 'foto_bukti') ?? '');
$skorWajah = ambil($data, 'skor_wajah');

if ($namaToko === '') {
    gagal('Nama toko wajib diisi.', 'MISSING_NAMA_TOKO', 400);
}
if (panjangTeks($namaToko) > 255) {
    gagal('Nama toko terlalu panjang (maks 255 karakter).', 'NAMA_TOKO_TOO_LONG', 400);
}

if ($alamat === '') {
    gagal('Alamat toko wajib diisi.', 'MISSING_ALAMAT', 400);
}

if ($hasilKunjungan === '') {
    gagal('Hasil kunjungan wajib diisi.', 'MISSING_HASIL', 400);
}
if (panjangTeks($hasilKunjungan) > 255) {
    gagal('Hasil kunjungan terlalu panjang (maks 255 karakter).', 'HASIL_TOO_LONG', 400);
}

// Foto wajib path hasil upload.php, bukan string sembarang.
$fotoBukti = str_replace('\\', '/', $fotoBukti);
if ($fotoBukti === '') {
    gagal('Foto bersama toko wajib diunggah.', 'MISSING_FOTO', 400);
}
if (!preg_match('#^uploads/kunjungan_[A-Za-z0-9._-]+$#', $fotoBukti)) {
    gagal('Foto bukti tidak valid. Ambil ulang foto.', 'INVALID_FOTO', 400);
}

$skorWajah = is_numeric($skorWajah) ? (float)$skorWajah : null;

try {
    $stmt = $pdo->prepare(
        "INSERT INTO tbl_kunjungan_toko_baru
            (id_sales, nama_toko, nama_pemilik, alamat, hasil_kunjungan, catatan,
             foto_bukti, skor_wajah, status, waktu_kunjungan)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?, 'Pending', NOW())"
    );
    $stmt->execute([
        (int)$pengguna['id_sales'],
        $namaToko,
        $namaPemilik !== '' ? $namaPemilik : null,
        $alamat,
        $hasilKunjungan,
        $catatan !== '' ? $catatan : null,
        $fotoBukti,
        $skorWajah,
    ]);

    $idKunjunganBaru = (int)$pdo->lastInsertId();
} catch (PDOException $e) {
    error_log('[kunjungan_toko_baru:create] ' . $e->getMessage());
    gagal('Kunjungan toko baru gagal disimpan.', 'KUNJUNGAN_BARU_FAILED', 500);
}

sukses(ambilKunjunganBaru($pdo, $idKunjunganBaru), 'Kunjungan toko baru berhasil dikirim.', 201);
