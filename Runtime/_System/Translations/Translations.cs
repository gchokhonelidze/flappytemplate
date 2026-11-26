#nullable enable

using System.Collections.Generic;

namespace FlappyTemplate
{
    // Every string the package's own windows show, in every locale ELocale names.
    //
    // One Row per key, one named argument per language. The arguments are all required, so a key added without
    // a Georgian string does not compile - which is the rule this file exists to enforce: a translation is
    // added to the list for every locale at once, or it is not added. Named arguments rather than positional
    // ones because a row is 22 strings long and a language shifted by one is a bug nobody would see until a
    // player did.
    //
    // Adding a string:
    //
    //   1. Name a key - area.thing, lower case, e.g. shop.buy_button.
    //   2. Write a Row for it below, in the block for its area, with all 22 languages filled in.
    //   3. Use it: Translator.T("shop.buy_button").
    //
    // A game keeps its own strings out of here and registers them instead - Translator.Add - so that updating
    // the package does not walk over them. See the README beside this file.
    public static class Translations
    {
        private static readonly Dictionary<ELocale, Dictionary<string, string>> byLocale = new();
        private static readonly List<string> keys = new();

        static Translations()
        {
            // Shared - a word that reads the same in the fairness window and the bet info window is one key,
            // so a better wording for it is a one-line change rather than a hunt.

            Row("common.na",
                en_US: "N/A", ru_RU: "Н/Д", fr_FR: "N/D", bn_BD: "প্রযোজ্য নয়",
                de_DE: "K/A", es_ES: "N/D", id_ID: "T/A", pt_PT: "N/D",
                tr_TR: "Yok", vi_VN: "Không có", ar_AE: "غير متاح", hi_IN: "लागू नहीं",
                th_TH: "ไม่มี", ja_JP: "該当なし", ko_KR: "해당 없음", zh_CN: "无",
                fil_PH: "Wala", ur_PK: "دستیاب نہیں", fa_IR: "موجود نیست", ms_MY: "Tiada",
                ka_GE: "არ არის", hy_AM: "Չկա");

            Row("common.hidden",
                en_US: "Hidden", ru_RU: "Скрыт", fr_FR: "Masqué", bn_BD: "গোপন",
                de_DE: "Verborgen", es_ES: "Oculto", id_ID: "Tersembunyi", pt_PT: "Oculto",
                tr_TR: "Gizli", vi_VN: "Đã ẩn", ar_AE: "مخفي", hi_IN: "छिपा हुआ",
                th_TH: "ซ่อนอยู่", ja_JP: "非表示", ko_KR: "숨김", zh_CN: "已隐藏",
                fil_PH: "Nakatago", ur_PK: "پوشیدہ", fa_IR: "پنهان", ms_MY: "Tersembunyi",
                ka_GE: "დამალული", hy_AM: "Թաքցված");

            Row("common.nonce",
                en_US: "Nonce", ru_RU: "Нонс", fr_FR: "Nonce", bn_BD: "নন্স",
                de_DE: "Nonce", es_ES: "Nonce", id_ID: "Nonce", pt_PT: "Nonce",
                tr_TR: "Nonce", vi_VN: "Nonce", ar_AE: "الرقم التسلسلي", hi_IN: "नॉन्स",
                th_TH: "Nonce", ja_JP: "ノンス", ko_KR: "논스", zh_CN: "随机数",
                fil_PH: "Nonce", ur_PK: "نانس", fa_IR: "نانس", ms_MY: "Nonce",
                ka_GE: "ნონსი", hy_AM: "Նոնս");

            Row("common.client_seed",
                en_US: "Client seed", ru_RU: "Клиентский сид", fr_FR: "Graine client", bn_BD: "ক্লায়েন্ট সিড",
                de_DE: "Client-Seed", es_ES: "Semilla del cliente", id_ID: "Seed klien", pt_PT: "Semente do cliente",
                tr_TR: "İstemci tohumu", vi_VN: "Seed khách hàng", ar_AE: "بذرة العميل", hi_IN: "क्लाइंट सीड",
                th_TH: "ซีดของผู้เล่น", ja_JP: "クライアントシード", ko_KR: "클라이언트 시드", zh_CN: "客户端种子",
                fil_PH: "Client seed", ur_PK: "کلائنٹ سیڈ", fa_IR: "بذر کلاینت", ms_MY: "Benih klien",
                ka_GE: "კლიენტის სიდი", hy_AM: "Հաճախորդի սերմ");

            Row("common.server_seed",
                en_US: "Server seed", ru_RU: "Серверный сид", fr_FR: "Graine serveur", bn_BD: "সার্ভার সিড",
                de_DE: "Server-Seed", es_ES: "Semilla del servidor", id_ID: "Seed server", pt_PT: "Semente do servidor",
                tr_TR: "Sunucu tohumu", vi_VN: "Seed máy chủ", ar_AE: "بذرة الخادم", hi_IN: "सर्वर सीड",
                th_TH: "ซีดของเซิร์ฟเวอร์", ja_JP: "サーバーシード", ko_KR: "서버 시드", zh_CN: "服务器种子",
                fil_PH: "Server seed", ur_PK: "سرور سیڈ", fa_IR: "بذر سرور", ms_MY: "Benih pelayan",
                ka_GE: "სერვერის სიდი", hy_AM: "Սերվերի սերմ");

            Row("common.block_hash",
                en_US: "Bitcoin last block hash", ru_RU: "Хеш последнего блока Bitcoin", fr_FR: "Hachage du dernier bloc Bitcoin", bn_BD: "বিটকয়েনের শেষ ব্লক হ্যাশ",
                de_DE: "Hash des letzten Bitcoin-Blocks", es_ES: "Hash del último bloque de Bitcoin", id_ID: "Hash blok Bitcoin terakhir", pt_PT: "Hash do último bloco de Bitcoin",
                tr_TR: "Son Bitcoin blok özeti", vi_VN: "Hash khối Bitcoin cuối cùng", ar_AE: "تجزئة آخر كتلة بيتكوين", hi_IN: "बिटकॉइन के अंतिम ब्लॉक का हैश",
                th_TH: "แฮชบล็อกล่าสุดของบิตคอยน์", ja_JP: "ビットコイン最新ブロックのハッシュ", ko_KR: "비트코인 마지막 블록 해시", zh_CN: "比特币最新区块哈希",
                fil_PH: "Hash ng huling Bitcoin block", ur_PK: "بٹ کوائن کے آخری بلاک کا ہیش", fa_IR: "هش آخرین بلاک بیت‌کوین", ms_MY: "Cincangan blok Bitcoin terakhir",
                ka_GE: "Bitcoin-ის ბოლო ბლოკის ჰეში", hy_AM: "Bitcoin-ի վերջին բլոկի հեշը");

            Row("common.server_sha512",
                en_US: "Server SHA-512", ru_RU: "SHA-512 сервера", fr_FR: "SHA-512 du serveur", bn_BD: "সার্ভার SHA-512",
                de_DE: "Server-SHA-512", es_ES: "SHA-512 del servidor", id_ID: "SHA-512 server", pt_PT: "SHA-512 do servidor",
                tr_TR: "Sunucu SHA-512", vi_VN: "SHA-512 máy chủ", ar_AE: "SHA-512 للخادم", hi_IN: "सर्वर SHA-512",
                th_TH: "SHA-512 ของเซิร์ฟเวอร์", ja_JP: "サーバー SHA-512", ko_KR: "서버 SHA-512", zh_CN: "服务器 SHA-512",
                fil_PH: "SHA-512 ng server", ur_PK: "سرور SHA-512", fa_IR: "SHA-512 سرور", ms_MY: "SHA-512 pelayan",
                ka_GE: "სერვერის SHA-512", hy_AM: "Սերվերի SHA-512");

            // Bet info window.

            Row("bet_info.title",
                en_US: "Bet info", ru_RU: "О ставке", fr_FR: "Détails du pari", bn_BD: "বাজির তথ্য",
                de_DE: "Wettdetails", es_ES: "Detalles de la apuesta", id_ID: "Info taruhan", pt_PT: "Detalhes da aposta",
                tr_TR: "Bahis bilgisi", vi_VN: "Thông tin cược", ar_AE: "معلومات الرهان", hi_IN: "बेट की जानकारी",
                th_TH: "ข้อมูลการเดิมพัน", ja_JP: "ベット情報", ko_KR: "베팅 정보", zh_CN: "投注详情",
                fil_PH: "Impormasyon ng taya", ur_PK: "شرط کی معلومات", fa_IR: "اطلاعات شرط", ms_MY: "Maklumat pertaruhan",
                ka_GE: "ფსონის ინფორმაცია", hy_AM: "Խաղադրույքի տվյալները");

            Row("bet_info.profit",
                en_US: "Profit", ru_RU: "Прибыль", fr_FR: "Gain", bn_BD: "লাভ",
                de_DE: "Gewinn", es_ES: "Beneficio", id_ID: "Keuntungan", pt_PT: "Lucro",
                tr_TR: "Kâr", vi_VN: "Lợi nhuận", ar_AE: "الربح", hi_IN: "मुनाफ़ा",
                th_TH: "กำไร", ja_JP: "利益", ko_KR: "수익", zh_CN: "盈利",
                fil_PH: "Tubo", ur_PK: "منافع", fa_IR: "سود", ms_MY: "Keuntungan",
                ka_GE: "მოგება", hy_AM: "Շահույթ");

            Row("bet_info.bet",
                en_US: "Bet", ru_RU: "Ставка", fr_FR: "Mise", bn_BD: "বাজি",
                de_DE: "Einsatz", es_ES: "Apuesta", id_ID: "Taruhan", pt_PT: "Aposta",
                tr_TR: "Bahis", vi_VN: "Tiền cược", ar_AE: "الرهان", hi_IN: "बेट",
                th_TH: "เดิมพัน", ja_JP: "ベット", ko_KR: "베팅", zh_CN: "投注",
                fil_PH: "Taya", ur_PK: "شرط", fa_IR: "شرط", ms_MY: "Pertaruhan",
                ka_GE: "ფსონი", hy_AM: "Խաղադրույք");

            Row("bet_info.payout",
                en_US: "Payout", ru_RU: "Выплата", fr_FR: "Paiement", bn_BD: "পরিশোধ",
                de_DE: "Auszahlung", es_ES: "Pago", id_ID: "Pembayaran", pt_PT: "Pagamento",
                tr_TR: "Ödeme", vi_VN: "Tiền thắng", ar_AE: "الدفع", hi_IN: "भुगतान",
                th_TH: "เงินรางวัล", ja_JP: "払い戻し", ko_KR: "지급액", zh_CN: "派彩",
                fil_PH: "Bayad", ur_PK: "ادائیگی", fa_IR: "پرداخت", ms_MY: "Pembayaran",
                ka_GE: "გადახდა", hy_AM: "Վճարում");

            Row("bet_info.player",
                en_US: "Player", ru_RU: "Игрок", fr_FR: "Joueur", bn_BD: "খেলোয়াড়",
                de_DE: "Spieler", es_ES: "Jugador", id_ID: "Pemain", pt_PT: "Jogador",
                tr_TR: "Oyuncu", vi_VN: "Người chơi", ar_AE: "اللاعب", hi_IN: "खिलाड़ी",
                th_TH: "ผู้เล่น", ja_JP: "プレイヤー", ko_KR: "플레이어", zh_CN: "玩家",
                fil_PH: "Manlalaro", ur_PK: "کھلاڑی", fa_IR: "بازیکن", ms_MY: "Pemain",
                ka_GE: "მოთამაშე", hy_AM: "Խաղացող");

            Row("bet_info.bet_id",
                en_US: "Bet's id", ru_RU: "ID ставки", fr_FR: "ID du pari", bn_BD: "বাজির আইডি",
                de_DE: "Wett-ID", es_ES: "ID de la apuesta", id_ID: "ID taruhan", pt_PT: "ID da aposta",
                tr_TR: "Bahis kimliği", vi_VN: "ID cược", ar_AE: "معرّف الرهان", hi_IN: "बेट आईडी",
                th_TH: "รหัสการเดิมพัน", ja_JP: "ベットID", ko_KR: "베팅 ID", zh_CN: "投注 ID",
                fil_PH: "ID ng taya", ur_PK: "شرط کی آئی ڈی", fa_IR: "شناسه شرط", ms_MY: "ID pertaruhan",
                ka_GE: "ფსონის ID", hy_AM: "Խաղադրույքի ID");

            Row("bet_info.game",
                en_US: "Game", ru_RU: "Игра", fr_FR: "Jeu", bn_BD: "গেম",
                de_DE: "Spiel", es_ES: "Juego", id_ID: "Permainan", pt_PT: "Jogo",
                tr_TR: "Oyun", vi_VN: "Trò chơi", ar_AE: "اللعبة", hi_IN: "गेम",
                th_TH: "เกม", ja_JP: "ゲーム", ko_KR: "게임", zh_CN: "游戏",
                fil_PH: "Laro", ur_PK: "گیم", fa_IR: "بازی", ms_MY: "Permainan",
                ka_GE: "თამაში", hy_AM: "Խաղ");

            Row("bet_info.time",
                en_US: "Time", ru_RU: "Время", fr_FR: "Heure", bn_BD: "সময়",
                de_DE: "Zeit", es_ES: "Hora", id_ID: "Waktu", pt_PT: "Hora",
                tr_TR: "Saat", vi_VN: "Thời gian", ar_AE: "الوقت", hi_IN: "समय",
                th_TH: "เวลา", ja_JP: "時刻", ko_KR: "시간", zh_CN: "时间",
                fil_PH: "Oras", ur_PK: "وقت", fa_IR: "زمان", ms_MY: "Masa",
                ka_GE: "დრო", hy_AM: "Ժամ");

            Row("bet_info.details",
                en_US: "Details", ru_RU: "Подробности", fr_FR: "Détails", bn_BD: "বিবরণ",
                de_DE: "Details", es_ES: "Detalles", id_ID: "Detail", pt_PT: "Detalhes",
                tr_TR: "Ayrıntılar", vi_VN: "Chi tiết", ar_AE: "التفاصيل", hi_IN: "विवरण",
                th_TH: "รายละเอียด", ja_JP: "詳細", ko_KR: "상세 정보", zh_CN: "详情",
                fil_PH: "Mga detalye", ur_PK: "تفصیلات", fa_IR: "جزئیات", ms_MY: "Butiran",
                ka_GE: "დეტალები", hy_AM: "Մանրամասներ");

            Row("bet_info.verify",
                en_US: "Verify", ru_RU: "Проверить", fr_FR: "Vérifier", bn_BD: "যাচাই করুন",
                de_DE: "Prüfen", es_ES: "Verificar", id_ID: "Verifikasi", pt_PT: "Verificar",
                tr_TR: "Doğrula", vi_VN: "Xác minh", ar_AE: "تحقق", hi_IN: "सत्यापित करें",
                th_TH: "ตรวจสอบ", ja_JP: "検証", ko_KR: "검증", zh_CN: "验证",
                fil_PH: "I-verify", ur_PK: "تصدیق کریں", fa_IR: "بررسی", ms_MY: "Sahkan",
                ka_GE: "შემოწმება", hy_AM: "Ստուգել");

            // Game history window.

            Row("game_history.title",
                en_US: "Game history", ru_RU: "История игры", fr_FR: "Historique du jeu", bn_BD: "গেমের ইতিহাস",
                de_DE: "Spielverlauf", es_ES: "Historial del juego", id_ID: "Riwayat permainan", pt_PT: "Histórico do jogo",
                tr_TR: "Oyun geçmişi", vi_VN: "Lịch sử trò chơi", ar_AE: "سجل اللعبة", hi_IN: "गेम इतिहास",
                th_TH: "ประวัติเกม", ja_JP: "ゲーム履歴", ko_KR: "게임 기록", zh_CN: "游戏历史",
                fil_PH: "Kasaysayan ng laro", ur_PK: "گیم کی تاریخ", fa_IR: "تاریخچه بازی", ms_MY: "Sejarah permainan",
                ka_GE: "თამაშის ისტორია", hy_AM: "Խաղի պատմություն");

            Row("game_history.total_bet_count",
                en_US: "Total bet count", ru_RU: "Всего ставок", fr_FR: "Nombre total de paris", bn_BD: "মোট বাজির সংখ্যা",
                de_DE: "Anzahl der Wetten", es_ES: "Número total de apuestas", id_ID: "Jumlah taruhan", pt_PT: "Número total de apostas",
                tr_TR: "Toplam bahis sayısı", vi_VN: "Tổng số cược", ar_AE: "إجمالي عدد الرهانات", hi_IN: "कुल बेट संख्या",
                th_TH: "จำนวนเดิมพันทั้งหมด", ja_JP: "ベット総数", ko_KR: "총 베팅 수", zh_CN: "总投注笔数",
                fil_PH: "Kabuuang bilang ng taya", ur_PK: "کل شرطوں کی تعداد", fa_IR: "تعداد کل شرط‌ها", ms_MY: "Jumlah bilangan pertaruhan",
                ka_GE: "ფსონების საერთო რაოდენობა", hy_AM: "Խաղադրույքների ընդհանուր թիվը");

            Row("game_history.total_bet_amount",
                en_US: "Total bet amount", ru_RU: "Сумма ставок", fr_FR: "Montant total misé", bn_BD: "মোট বাজির পরিমাণ",
                de_DE: "Gesamteinsatz", es_ES: "Importe total apostado", id_ID: "Total nilai taruhan", pt_PT: "Valor total apostado",
                tr_TR: "Toplam bahis tutarı", vi_VN: "Tổng tiền cược", ar_AE: "إجمالي مبلغ الرهان", hi_IN: "कुल बेट राशि",
                th_TH: "ยอดเดิมพันรวม", ja_JP: "ベット総額", ko_KR: "총 베팅 금액", zh_CN: "总投注金额",
                fil_PH: "Kabuuang halaga ng taya", ur_PK: "کل شرط کی رقم", fa_IR: "مبلغ کل شرط‌ها", ms_MY: "Jumlah amaun pertaruhan",
                ka_GE: "ფსონების საერთო თანხა", hy_AM: "Խաղադրույքների ընդհանուր գումարը");

            Row("game_history.total_profit",
                en_US: "Total profit", ru_RU: "Общая прибыль", fr_FR: "Gain total", bn_BD: "মোট লাভ",
                de_DE: "Gesamtgewinn", es_ES: "Beneficio total", id_ID: "Total keuntungan", pt_PT: "Lucro total",
                tr_TR: "Toplam kâr", vi_VN: "Tổng lợi nhuận", ar_AE: "إجمالي الربح", hi_IN: "कुल मुनाफ़ा",
                th_TH: "กำไรรวม", ja_JP: "合計利益", ko_KR: "총 수익", zh_CN: "总盈利",
                fil_PH: "Kabuuang tubo", ur_PK: "کل منافع", fa_IR: "سود کل", ms_MY: "Jumlah keuntungan",
                ka_GE: "საერთო მოგება", hy_AM: "Ընդհանուր շահույթ");

            Row("game_history.no_bets",
                en_US: "No bets on this round", ru_RU: "На этот раунд ставок нет", fr_FR: "Aucun pari sur ce tour", bn_BD: "এই রাউন্ডে কোনো বাজি নেই",
                de_DE: "Keine Wetten in dieser Runde", es_ES: "Sin apuestas en esta ronda", id_ID: "Tidak ada taruhan di ronde ini", pt_PT: "Sem apostas nesta ronda",
                tr_TR: "Bu turda bahis yok", vi_VN: "Không có cược ở vòng này", ar_AE: "لا رهانات في هذه الجولة", hi_IN: "इस राउंड में कोई बेट नहीं",
                th_TH: "ไม่มีการเดิมพันในรอบนี้", ja_JP: "このラウンドのベットはありません", ko_KR: "이 라운드에 베팅이 없습니다", zh_CN: "本局没有投注",
                fil_PH: "Walang taya sa round na ito", ur_PK: "اس راؤنڈ میں کوئی شرط نہیں", fa_IR: "در این دور شرطی وجود ندارد", ms_MY: "Tiada pertaruhan pada pusingan ini",
                ka_GE: "ამ რაუნდზე ფსონები არ არის", hy_AM: "Այս ռաունդում խաղադրույքներ չկան");

            Row("game_history.unavailable",
                en_US: "This round is no longer available", ru_RU: "Этот раунд больше недоступен", fr_FR: "Ce tour n'est plus disponible", bn_BD: "এই রাউন্ডটি আর উপলব্ধ নেই",
                de_DE: "Diese Runde ist nicht mehr verfügbar", es_ES: "Esta ronda ya no está disponible", id_ID: "Ronde ini sudah tidak tersedia", pt_PT: "Esta ronda já não está disponível",
                tr_TR: "Bu tur artık mevcut değil", vi_VN: "Vòng này không còn khả dụng", ar_AE: "هذه الجولة لم تعد متاحة", hi_IN: "यह राउंड अब उपलब्ध नहीं है",
                th_TH: "รอบนี้ไม่มีให้ดูแล้ว", ja_JP: "このラウンドはもう表示できません", ko_KR: "이 라운드는 더 이상 볼 수 없습니다", zh_CN: "本局已无法查看",
                fil_PH: "Hindi na available ang round na ito", ur_PK: "یہ راؤنڈ اب دستیاب نہیں ہے", fa_IR: "این دور دیگر در دسترس نیست", ms_MY: "Pusingan ini tidak lagi tersedia",
                ka_GE: "ეს რაუნდი აღარ არის ხელმისაწვდომი", hy_AM: "Այս ռաունդն այլևս հասանելի չէ");

            // Bet info sheet - the other way of drawing a bet. Its title, totals and seeds are the bet info and
            // game history windows' and the common ones above; these are only what it adds.

            Row("bet_info.round_id",
                en_US: "Round ID", ru_RU: "ID раунда", fr_FR: "ID du tour", bn_BD: "রাউন্ড আইডি",
                de_DE: "Runden-ID", es_ES: "ID de la ronda", id_ID: "ID ronde", pt_PT: "ID da ronda",
                tr_TR: "Tur kimliği", vi_VN: "ID vòng", ar_AE: "معرّف الجولة", hi_IN: "राउंड आईडी",
                th_TH: "รหัสรอบ", ja_JP: "ラウンドID", ko_KR: "라운드 ID", zh_CN: "回合 ID",
                fil_PH: "ID ng round", ur_PK: "راؤنڈ کی آئی ڈی", fa_IR: "شناسه دور", ms_MY: "ID pusingan",
                ka_GE: "რაუნდის ID", hy_AM: "Ռաունդի ID");

            Row("bet_info.server_sha512",
                en_US: "Server seed's SHA512 hash", ru_RU: "SHA512-хеш серверного сида", fr_FR: "Hachage SHA512 de la graine serveur", bn_BD: "সার্ভার সিডের SHA512 হ্যাশ",
                de_DE: "SHA512-Hash des Server-Seeds", es_ES: "Hash SHA512 de la semilla del servidor", id_ID: "Hash SHA512 seed server", pt_PT: "Hash SHA512 da semente do servidor",
                tr_TR: "Sunucu tohumunun SHA512 özeti", vi_VN: "Hash SHA512 của seed máy chủ", ar_AE: "تجزئة SHA512 لبذرة الخادم", hi_IN: "सर्वर सीड का SHA512 हैश",
                th_TH: "แฮช SHA512 ของซีดเซิร์ฟเวอร์", ja_JP: "サーバーシードの SHA512 ハッシュ", ko_KR: "서버 시드의 SHA512 해시", zh_CN: "服务器种子的 SHA512 哈希",
                fil_PH: "SHA512 hash ng server seed", ur_PK: "سرور سیڈ کا SHA512 ہیش", fa_IR: "هش SHA512 بذر سرور", ms_MY: "Cincangan SHA512 benih pelayan",
                ka_GE: "სერვერის სიდის SHA512 ჰეში", hy_AM: "Սերվերի սերմի SHA512 հեշը");

            Row("bet_info.round_bets",
                en_US: "Round Bets", ru_RU: "Ставки раунда", fr_FR: "Paris du tour", bn_BD: "রাউন্ডের বাজি",
                de_DE: "Wetten der Runde", es_ES: "Apuestas de la ronda", id_ID: "Taruhan ronde", pt_PT: "Apostas da ronda",
                tr_TR: "Tur bahisleri", vi_VN: "Cược trong vòng", ar_AE: "رهانات الجولة", hi_IN: "राउंड की बेट",
                th_TH: "การเดิมพันในรอบ", ja_JP: "ラウンドのベット", ko_KR: "라운드 베팅", zh_CN: "本回合投注",
                fil_PH: "Mga taya sa round", ur_PK: "راؤنڈ کی شرطیں", fa_IR: "شرط‌های دور", ms_MY: "Pertaruhan pusingan",
                ka_GE: "რაუნდის ფსონები", hy_AM: "Ռաունդի խաղադրույքները");

            // Fairness window.

            Row("fairness.title",
                en_US: "Fairness", ru_RU: "Честность", fr_FR: "Équité", bn_BD: "ন্যায্যতা",
                de_DE: "Fairness", es_ES: "Equidad", id_ID: "Keadilan", pt_PT: "Equidade",
                tr_TR: "Adillik", vi_VN: "Công bằng", ar_AE: "النزاهة", hi_IN: "निष्पक्षता",
                th_TH: "ความยุติธรรม", ja_JP: "公正性", ko_KR: "공정성", zh_CN: "公平性",
                fil_PH: "Pagiging patas", ur_PK: "شفافیت", fa_IR: "انصاف", ms_MY: "Keadilan",
                ka_GE: "სამართლიანობა", hy_AM: "Արդարություն");

            Row("fairness.new_client_seed",
                en_US: "New client seed", ru_RU: "Новый клиентский сид", fr_FR: "Nouvelle graine client", bn_BD: "নতুন ক্লায়েন্ট সিড",
                de_DE: "Neuer Client-Seed", es_ES: "Nueva semilla del cliente", id_ID: "Seed klien baru", pt_PT: "Nova semente do cliente",
                tr_TR: "Yeni istemci tohumu", vi_VN: "Seed khách hàng mới", ar_AE: "بذرة عميل جديدة", hi_IN: "नया क्लाइंट सीड",
                th_TH: "ซีดของผู้เล่นใหม่", ja_JP: "新しいクライアントシード", ko_KR: "새 클라이언트 시드", zh_CN: "新客户端种子",
                fil_PH: "Bagong client seed", ur_PK: "نیا کلائنٹ سیڈ", fa_IR: "بذر کلاینت جدید", ms_MY: "Benih klien baharu",
                ka_GE: "ახალი კლიენტის სიდი", hy_AM: "Նոր հաճախորդի սերմ");

            Row("fairness.randomize",
                en_US: "Randomize", ru_RU: "Случайно", fr_FR: "Aléatoire", bn_BD: "এলোমেলো করুন",
                de_DE: "Zufällig", es_ES: "Aleatorizar", id_ID: "Acak", pt_PT: "Aleatorizar",
                tr_TR: "Rastgele", vi_VN: "Ngẫu nhiên", ar_AE: "عشوائي", hi_IN: "यादृच्छिक करें",
                th_TH: "สุ่ม", ja_JP: "ランダム", ko_KR: "무작위", zh_CN: "随机生成",
                fil_PH: "I-random", ur_PK: "بے ترتیب", fa_IR: "تصادفی", ms_MY: "Rawak",
                ka_GE: "შემთხვევითი", hy_AM: "Պատահական");

            Row("fairness.current_pair",
                en_US: "Current seed pair", ru_RU: "Текущая пара сидов", fr_FR: "Paire de graines actuelle", bn_BD: "বর্তমান সিড জোড়া",
                de_DE: "Aktuelles Seed-Paar", es_ES: "Par de semillas actual", id_ID: "Pasangan seed saat ini", pt_PT: "Par de sementes atual",
                tr_TR: "Geçerli tohum çifti", vi_VN: "Cặp seed hiện tại", ar_AE: "زوج البذور الحالي", hi_IN: "मौजूदा सीड जोड़ी",
                th_TH: "คู่ซีดปัจจุบัน", ja_JP: "現在のシードペア", ko_KR: "현재 시드 쌍", zh_CN: "当前种子对",
                fil_PH: "Kasalukuyang seed pair", ur_PK: "موجودہ سیڈ جوڑا", fa_IR: "جفت بذر فعلی", ms_MY: "Pasangan benih semasa",
                ka_GE: "მიმდინარე სიდების წყვილი", hy_AM: "Ընթացիկ սերմերի զույգ");

            Row("fairness.previous_pair",
                en_US: "Previous seed pair", ru_RU: "Предыдущая пара сидов", fr_FR: "Paire de graines précédente", bn_BD: "পূর্ববর্তী সিড জোড়া",
                de_DE: "Vorheriges Seed-Paar", es_ES: "Par de semillas anterior", id_ID: "Pasangan seed sebelumnya", pt_PT: "Par de sementes anterior",
                tr_TR: "Önceki tohum çifti", vi_VN: "Cặp seed trước", ar_AE: "زوج البذور السابق", hi_IN: "पिछली सीड जोड़ी",
                th_TH: "คู่ซีดก่อนหน้า", ja_JP: "前回のシードペア", ko_KR: "이전 시드 쌍", zh_CN: "上一个种子对",
                fil_PH: "Nakaraang seed pair", ur_PK: "پچھلا سیڈ جوڑا", fa_IR: "جفت بذر قبلی", ms_MY: "Pasangan benih sebelumnya",
                ka_GE: "წინა სიდების წყვილი", hy_AM: "Նախորդ սերմերի զույգ");

            Row("fairness.server_sha512",
                en_US: "Server seed's SHA512 hash", ru_RU: "SHA512-хеш серверного сида", fr_FR: "Hachage SHA512 de la graine serveur", bn_BD: "সার্ভার সিডের SHA512 হ্যাশ",
                de_DE: "SHA512-Hash des Server-Seeds", es_ES: "Hash SHA512 de la semilla del servidor", id_ID: "Hash SHA512 seed server", pt_PT: "Hash SHA512 da semente do servidor",
                tr_TR: "Sunucu tohumunun SHA512 özeti", vi_VN: "Hash SHA512 của seed máy chủ", ar_AE: "تجزئة SHA512 لبذرة الخادم", hi_IN: "सर्वर सीड का SHA512 हैश",
                th_TH: "แฮช SHA512 ของซีดเซิร์ฟเวอร์", ja_JP: "サーバーシードの SHA512 ハッシュ", ko_KR: "서버 시드의 SHA512 해시", zh_CN: "服务器种子的 SHA512 哈希",
                fil_PH: "SHA512 hash ng server seed", ur_PK: "سرور سیڈ کا SHA512 ہیش", fa_IR: "هش SHA512 بذر سرور", ms_MY: "Cincangan SHA512 benih pelayan",
                ka_GE: "სერვერის სიდის SHA512 ჰეში", hy_AM: "Սերվերի սերմի SHA512 հեշը");

            Row("fairness.bets_made",
                en_US: "Bets made with pair", ru_RU: "Ставок с этой парой", fr_FR: "Paris faits avec cette paire", bn_BD: "এই জোড়া দিয়ে করা বাজি",
                de_DE: "Wetten mit diesem Paar", es_ES: "Apuestas hechas con el par", id_ID: "Taruhan dengan pasangan ini", pt_PT: "Apostas feitas com o par",
                tr_TR: "Bu çiftle yapılan bahisler", vi_VN: "Số cược với cặp này", ar_AE: "الرهانات بهذا الزوج", hi_IN: "इस जोड़ी से लगाई गई बेट",
                th_TH: "การเดิมพันด้วยคู่ซีดนี้", ja_JP: "このペアでのベット数", ko_KR: "이 시드 쌍으로 한 베팅", zh_CN: "使用该种子对的投注数",
                fil_PH: "Mga tayang ginawa sa pares na ito", ur_PK: "اس جوڑے سے لگائی گئی شرطیں", fa_IR: "شرط‌های انجام‌شده با این جفت", ms_MY: "Pertaruhan dengan pasangan ini",
                ka_GE: "ამ წყვილით გაკეთებული ფსონები", hy_AM: "Այս զույգով կատարված խաղադրույքներ");

            // Statistics window.

            Row("statistics.title",
                en_US: "Statistics", ru_RU: "Статистика", fr_FR: "Statistiques", bn_BD: "পরিসংখ্যান",
                de_DE: "Statistik", es_ES: "Estadísticas", id_ID: "Statistik", pt_PT: "Estatísticas",
                tr_TR: "İstatistikler", vi_VN: "Thống kê", ar_AE: "الإحصائيات", hi_IN: "आँकड़े",
                th_TH: "สถิติ", ja_JP: "統計", ko_KR: "통계", zh_CN: "统计",
                fil_PH: "Estadistika", ur_PK: "اعداد و شمار", fa_IR: "آمار", ms_MY: "Statistik",
                ka_GE: "სტატისტიკა", hy_AM: "Վիճակագրություն");

            Row("statistics.current",
                en_US: "Current", ru_RU: "Текущая", fr_FR: "Actuel", bn_BD: "বর্তমান",
                de_DE: "Aktuell", es_ES: "Actual", id_ID: "Saat ini", pt_PT: "Atual",
                tr_TR: "Güncel", vi_VN: "Hiện tại", ar_AE: "الحالي", hi_IN: "मौजूदा",
                th_TH: "ปัจจุบัน", ja_JP: "現在", ko_KR: "현재", zh_CN: "当前",
                fil_PH: "Kasalukuyan", ur_PK: "موجودہ", fa_IR: "فعلی", ms_MY: "Semasa",
                ka_GE: "მიმდინარე", hy_AM: "Ընթացիկ");

            Row("statistics.overall",
                en_US: "Overall", ru_RU: "Общая", fr_FR: "Global", bn_BD: "সামগ্রিক",
                de_DE: "Gesamt", es_ES: "Total", id_ID: "Keseluruhan", pt_PT: "Geral",
                tr_TR: "Genel", vi_VN: "Tổng thể", ar_AE: "الإجمالي", hi_IN: "कुल",
                th_TH: "ทั้งหมด", ja_JP: "全体", ko_KR: "전체", zh_CN: "总计",
                fil_PH: "Kabuuan", ur_PK: "مجموعی", fa_IR: "کلی", ms_MY: "Keseluruhan",
                ka_GE: "საერთო", hy_AM: "Ընդհանուր");

            Row("statistics.total_wagered",
                en_US: "Total wagered", ru_RU: "Всего поставлено", fr_FR: "Total misé", bn_BD: "মোট বাজি ধরা",
                de_DE: "Gesamteinsatz", es_ES: "Total apostado", id_ID: "Total taruhan", pt_PT: "Total apostado",
                tr_TR: "Toplam bahis", vi_VN: "Tổng tiền cược", ar_AE: "إجمالي الرهانات", hi_IN: "कुल दांव",
                th_TH: "ยอดเดิมพันรวม", ja_JP: "合計ベット額", ko_KR: "총 베팅액", zh_CN: "总投注额",
                fil_PH: "Kabuuang taya", ur_PK: "کل شرط", fa_IR: "مجموع شرط‌بندی", ms_MY: "Jumlah pertaruhan",
                ka_GE: "სულ დადებული", hy_AM: "Ընդհանուր խաղադրույք");

            Row("statistics.counts",
                en_US: "Bets / Wins / Losses", ru_RU: "Ставки / Победы / Поражения", fr_FR: "Paris / Gains / Pertes", bn_BD: "বাজি / জয় / হার",
                de_DE: "Wetten / Gewinne / Verluste", es_ES: "Apuestas / Victorias / Derrotas", id_ID: "Taruhan / Menang / Kalah", pt_PT: "Apostas / Vitórias / Derrotas",
                tr_TR: "Bahis / Kazanç / Kayıp", vi_VN: "Cược / Thắng / Thua", ar_AE: "الرهانات / الفوز / الخسارة", hi_IN: "बेट / जीत / हार",
                th_TH: "เดิมพัน / ชนะ / แพ้", ja_JP: "ベット / 勝ち / 負け", ko_KR: "베팅 / 승 / 패", zh_CN: "投注 / 胜 / 负",
                fil_PH: "Taya / Panalo / Talo", ur_PK: "شرطیں / جیت / ہار", fa_IR: "شرط‌ها / بردها / باخت‌ها", ms_MY: "Pertaruhan / Menang / Kalah",
                ka_GE: "ფსონები / მოგება / წაგება", hy_AM: "Խաղադրույքներ / Հաղթանակ / Պարտություն");

            Row("statistics.revenue",
                en_US: "Revenue", ru_RU: "Доход", fr_FR: "Revenus", bn_BD: "আয়",
                de_DE: "Ertrag", es_ES: "Ingresos", id_ID: "Pendapatan", pt_PT: "Receita",
                tr_TR: "Gelir", vi_VN: "Doanh thu", ar_AE: "الإيرادات", hi_IN: "आय",
                th_TH: "รายรับ", ja_JP: "収益", ko_KR: "수입", zh_CN: "收益",
                fil_PH: "Kita", ur_PK: "آمدنی", fa_IR: "درآمد", ms_MY: "Pendapatan",
                ka_GE: "შემოსავალი", hy_AM: "Եկամուտ");

            Row("statistics.total_profit",
                en_US: "Total profit", ru_RU: "Общая прибыль", fr_FR: "Bénéfice total", bn_BD: "মোট লাভ",
                de_DE: "Gesamtgewinn", es_ES: "Beneficio total", id_ID: "Total keuntungan", pt_PT: "Lucro total",
                tr_TR: "Toplam kâr", vi_VN: "Tổng lợi nhuận", ar_AE: "إجمالي الربح", hi_IN: "कुल मुनाफ़ा",
                th_TH: "กำไรรวม", ja_JP: "合計利益", ko_KR: "총 수익", zh_CN: "总盈利",
                fil_PH: "Kabuuang tubo", ur_PK: "کل منافع", fa_IR: "سود کل", ms_MY: "Jumlah keuntungan",
                ka_GE: "სულ მოგება", hy_AM: "Ընդհանուր շահույթ");

            Row("statistics.luck",
                en_US: "Luck", ru_RU: "Удача", fr_FR: "Chance", bn_BD: "ভাগ্য",
                de_DE: "Glück", es_ES: "Suerte", id_ID: "Keberuntungan", pt_PT: "Sorte",
                tr_TR: "Şans", vi_VN: "May mắn", ar_AE: "الحظ", hi_IN: "भाग्य",
                th_TH: "โชค", ja_JP: "運", ko_KR: "행운", zh_CN: "幸运值",
                fil_PH: "Suwerte", ur_PK: "قسمت", fa_IR: "شانس", ms_MY: "Tuah",
                ka_GE: "იღბალი", hy_AM: "Հաջողություն");

            // Hotkeys. The window lists what each bound key does, and the game supplies those labels itself -
            // so what is here is the dialog's own furniture and the switch along the bottom of it. Its caption
            // says which way things stand rather than what pressing it would do, which is how the web front's
            // button reads, so the two clients say the same thing about the same setting.

            Row("hotkeys.title",
                en_US: "Hotkeys", ru_RU: "Горячие клавиши", fr_FR: "Raccourcis", bn_BD: "হটকি",
                de_DE: "Tastenkürzel", es_ES: "Atajos", id_ID: "Tombol cepat", pt_PT: "Atalhos",
                tr_TR: "Kısayollar", vi_VN: "Phím nóng", ar_AE: "مفاتيح الاختصار", hi_IN: "हॉटकी",
                th_TH: "ปุ่มลัด", ja_JP: "ショートカット", ko_KR: "단축키", zh_CN: "快捷键",
                fil_PH: "Mga hotkey", ur_PK: "شارٹ کٹ کیز", fa_IR: "کلیدهای میان‌بر", ms_MY: "Kekunci pintas",
                ka_GE: "ცხელი კლავიშები", hy_AM: "Թեժ ստեղներ");

            Row("hotkeys.on",
                en_US: "Hotkeys on", ru_RU: "Клавиши включены", fr_FR: "Raccourcis activés", bn_BD: "হটকি চালু",
                de_DE: "Kürzel ein", es_ES: "Atajos activados", id_ID: "Tombol cepat aktif", pt_PT: "Atalhos ativados",
                tr_TR: "Kısayollar açık", vi_VN: "Phím nóng bật", ar_AE: "الاختصارات مفعّلة", hi_IN: "हॉटकी चालू",
                th_TH: "เปิดปุ่มลัด", ja_JP: "ショートカット オン", ko_KR: "단축키 켜짐", zh_CN: "快捷键已开启",
                fil_PH: "Bukás ang hotkeys", ur_PK: "شارٹ کٹ آن", fa_IR: "میان‌برها روشن", ms_MY: "Kekunci pintas hidup",
                ka_GE: "ცხელი კლავიშები ჩართულია", hy_AM: "Թեժ ստեղները միացված են");

            Row("hotkeys.off",
                en_US: "Hotkeys off", ru_RU: "Клавиши отключены", fr_FR: "Raccourcis désactivés", bn_BD: "হটকি বন্ধ",
                de_DE: "Kürzel aus", es_ES: "Atajos desactivados", id_ID: "Tombol cepat nonaktif", pt_PT: "Atalhos desativados",
                tr_TR: "Kısayollar kapalı", vi_VN: "Phím nóng tắt", ar_AE: "الاختصارات معطّلة", hi_IN: "हॉटकी बंद",
                th_TH: "ปิดปุ่มลัด", ja_JP: "ショートカット オフ", ko_KR: "단축키 꺼짐", zh_CN: "快捷键已关闭",
                fil_PH: "Sarado ang hotkeys", ur_PK: "شارٹ کٹ آف", fa_IR: "میان‌برها خاموش", ms_MY: "Kekunci pintas mati",
                ka_GE: "ცხელი კლავიშები გამორთულია", hy_AM: "Թեժ ստեղները անջատված են");

            Row("hotkeys.none",
                en_US: "No hotkeys bound", ru_RU: "Клавиши не назначены", fr_FR: "Aucun raccourci défini", bn_BD: "কোনো হটকি নির্ধারিত নেই",
                de_DE: "Keine Kürzel belegt", es_ES: "Ningún atajo asignado", id_ID: "Belum ada tombol cepat", pt_PT: "Nenhum atalho definido",
                tr_TR: "Atanmış kısayol yok", vi_VN: "Chưa gán phím nóng", ar_AE: "لا توجد اختصارات معيّنة", hi_IN: "कोई हॉटकी सेट नहीं",
                th_TH: "ยังไม่ได้ตั้งปุ่มลัด", ja_JP: "ショートカットは未設定", ko_KR: "지정된 단축키 없음", zh_CN: "尚未设置快捷键",
                fil_PH: "Walang nakatakdang hotkey", ur_PK: "کوئی شارٹ کٹ مقرر نہیں", fa_IR: "میان‌بری تعریف نشده", ms_MY: "Tiada kekunci pintas ditetapkan",
                ka_GE: "ცხელი კლავიშები არ არის მითითებული", hy_AM: "Թեժ ստեղներ նշանակված չեն");

            // Sound. Two cards, each a switch and a volume, and nothing else to say: the number beside a slider
            // is a percentage, which needs no wording, and the switch says which way it stands by being green
            // or grey rather than by carrying a caption.

            Row("sound.title",
                en_US: "Sound", ru_RU: "Звук", fr_FR: "Son", bn_BD: "শব্দ",
                de_DE: "Ton", es_ES: "Sonido", id_ID: "Suara", pt_PT: "Som",
                tr_TR: "Ses", vi_VN: "Âm thanh", ar_AE: "الصوت", hi_IN: "ध्वनि",
                th_TH: "เสียง", ja_JP: "サウンド", ko_KR: "사운드", zh_CN: "声音",
                fil_PH: "Tunog", ur_PK: "آواز", fa_IR: "صدا", ms_MY: "Bunyi",
                ka_GE: "ხმა", hy_AM: "Ձայն");

            Row("sound.effects",
                en_US: "Sound effects", ru_RU: "Звуковые эффекты", fr_FR: "Effets sonores", bn_BD: "সাউন্ড এফেক্ট",
                de_DE: "Soundeffekte", es_ES: "Efectos de sonido", id_ID: "Efek suara", pt_PT: "Efeitos sonoros",
                tr_TR: "Ses efektleri", vi_VN: "Hiệu ứng âm thanh", ar_AE: "المؤثرات الصوتية", hi_IN: "ध्वनि प्रभाव",
                th_TH: "เอฟเฟกต์เสียง", ja_JP: "効果音", ko_KR: "효과음", zh_CN: "音效",
                fil_PH: "Mga sound effect", ur_PK: "صوتی اثرات", fa_IR: "جلوه‌های صوتی", ms_MY: "Kesan bunyi",
                ka_GE: "ხმოვანი ეფექტები", hy_AM: "Ձայնային էֆեկտներ");

            Row("sound.music",
                en_US: "Music", ru_RU: "Музыка", fr_FR: "Musique", bn_BD: "সঙ্গীত",
                de_DE: "Musik", es_ES: "Música", id_ID: "Musik", pt_PT: "Música",
                tr_TR: "Müzik", vi_VN: "Nhạc nền", ar_AE: "الموسيقى", hi_IN: "संगीत",
                th_TH: "เพลง", ja_JP: "音楽", ko_KR: "음악", zh_CN: "音乐",
                fil_PH: "Musika", ur_PK: "موسیقی", fa_IR: "موسیقی", ms_MY: "Muzik",
                ka_GE: "მუსიკა", hy_AM: "Երաժշտություն");

            // Navbar. Its other four captions are statistics.title, fairness.title, hotkeys.title and
            // sound.title above - the bar opens those windows, and a button named one thing while the dialog it
            // opens is named another reads as two features.

            Row("navbar.home",
                en_US: "Home", ru_RU: "На главную", fr_FR: "Accueil", bn_BD: "হোম",
                de_DE: "Startseite", es_ES: "Inicio", id_ID: "Beranda", pt_PT: "Início",
                tr_TR: "Ana sayfa", vi_VN: "Trang chủ", ar_AE: "الرئيسية", hi_IN: "होम",
                th_TH: "หน้าหลัก", ja_JP: "ホーム", ko_KR: "홈", zh_CN: "主页",
                fil_PH: "Home", ur_PK: "ہوم", fa_IR: "خانه", ms_MY: "Laman utama",
                ka_GE: "მთავარი", hy_AM: "Գլխավոր");

            // How to play. The title is also the navbar button's caption, so the "?" and the dialog it opens
            // are called the same thing.

            Row("how_to_play.title",
                en_US: "How to play", ru_RU: "Как играть", fr_FR: "Comment jouer", bn_BD: "কিভাবে খেলবেন",
                de_DE: "Spielanleitung", es_ES: "Cómo jugar", id_ID: "Cara bermain", pt_PT: "Como jogar",
                tr_TR: "Nasıl oynanır", vi_VN: "Cách chơi", ar_AE: "كيفية اللعب", hi_IN: "कैसे खेलें",
                th_TH: "วิธีเล่น", ja_JP: "遊び方", ko_KR: "게임 방법", zh_CN: "玩法说明",
                fil_PH: "Paano maglaro", ur_PK: "کھیلنے کا طریقہ", fa_IR: "نحوه بازی", ms_MY: "Cara bermain",
                ka_GE: "როგორ ვითამაშოთ", hy_AM: "Ինչպես խաղալ");

            Row("how_to_play.view_more",
                en_US: "View more", ru_RU: "Подробнее", fr_FR: "Voir plus", bn_BD: "আরও দেখুন",
                de_DE: "Mehr anzeigen", es_ES: "Ver más", id_ID: "Lihat selengkapnya", pt_PT: "Ver mais",
                tr_TR: "Daha fazla göster", vi_VN: "Xem thêm", ar_AE: "عرض المزيد", hi_IN: "और देखें",
                th_TH: "ดูเพิ่มเติม", ja_JP: "もっと見る", ko_KR: "더 보기", zh_CN: "查看更多",
                fil_PH: "Tingnan pa", ur_PK: "مزید دیکھیں", fa_IR: "مشاهده بیشتر", ms_MY: "Lihat lagi",
                ka_GE: "მეტის ნახვა", hy_AM: "Տեսնել ավելին");

            Row("how_to_play.view_less",
                en_US: "View less", ru_RU: "Свернуть", fr_FR: "Voir moins", bn_BD: "কম দেখুন",
                de_DE: "Weniger anzeigen", es_ES: "Ver menos", id_ID: "Lihat lebih sedikit", pt_PT: "Ver menos",
                tr_TR: "Daha az göster", vi_VN: "Thu gọn", ar_AE: "عرض أقل", hi_IN: "कम देखें",
                th_TH: "ดูน้อยลง", ja_JP: "簡略表示", ko_KR: "간략히", zh_CN: "收起",
                fil_PH: "Bawasan", ur_PK: "کم دیکھیں", fa_IR: "مشاهده کمتر", ms_MY: "Lihat kurang",
                ka_GE: "ნაკლების ნახვა", hy_AM: "Տեսնել ավելի քիչ");

            Row("how_to_play.close",
                en_US: "Close", ru_RU: "Закрыть", fr_FR: "Fermer", bn_BD: "বন্ধ করুন",
                de_DE: "Schließen", es_ES: "Cerrar", id_ID: "Tutup", pt_PT: "Fechar",
                tr_TR: "Kapat", vi_VN: "Đóng", ar_AE: "إغلاق", hi_IN: "बंद करें",
                th_TH: "ปิด", ja_JP: "閉じる", ko_KR: "닫기", zh_CN: "关闭",
                fil_PH: "Isara", ur_PK: "بند کریں", fa_IR: "بستن", ms_MY: "Tutup",
                ka_GE: "დახურვა", hy_AM: "Փակել");

            // The slot layout. Min, Max and Play are also what the hotkeys window calls their keys.

            Row("slot.bet_amount",
                en_US: "Bet amount", ru_RU: "Сумма ставки", fr_FR: "Mise", bn_BD: "বাজির পরিমাণ",
                de_DE: "Einsatz", es_ES: "Apuesta", id_ID: "Jumlah taruhan", pt_PT: "Valor da aposta",
                tr_TR: "Bahis tutarı", vi_VN: "Số tiền cược", ar_AE: "مبلغ الرهان", hi_IN: "दांव राशि",
                th_TH: "จำนวนเดิมพัน", ja_JP: "ベット額", ko_KR: "베팅 금액", zh_CN: "投注金额",
                fil_PH: "Halaga ng taya", ur_PK: "شرط کی رقم", fa_IR: "مبلغ شرط", ms_MY: "Jumlah pertaruhan",
                ka_GE: "ფსონის თანხა", hy_AM: "Խաղադրույք");

            Row("slot.min",
                en_US: "Min", ru_RU: "Мин", fr_FR: "Min", bn_BD: "সর্বনিম্ন",
                de_DE: "Min", es_ES: "Mín", id_ID: "Min", pt_PT: "Mín",
                tr_TR: "Min", vi_VN: "Tối thiểu", ar_AE: "الأدنى", hi_IN: "न्यूनतम",
                th_TH: "ต่ำสุด", ja_JP: "最小", ko_KR: "최소", zh_CN: "最小",
                fil_PH: "Min", ur_PK: "کم از کم", fa_IR: "حداقل", ms_MY: "Min",
                ka_GE: "მინ", hy_AM: "Նվազ");

            Row("slot.max",
                en_US: "Max", ru_RU: "Макс", fr_FR: "Max", bn_BD: "সর্বোচ্চ",
                de_DE: "Max", es_ES: "Máx", id_ID: "Maks", pt_PT: "Máx",
                tr_TR: "Maks", vi_VN: "Tối đa", ar_AE: "الأقصى", hi_IN: "अधिकतम",
                th_TH: "สูงสุด", ja_JP: "最大", ko_KR: "최대", zh_CN: "最大",
                fil_PH: "Max", ur_PK: "زیادہ سے زیادہ", fa_IR: "حداکثر", ms_MY: "Maks",
                ka_GE: "მაქს", hy_AM: "Առավ");

            Row("slot.play",
                en_US: "Play", ru_RU: "Играть", fr_FR: "Jouer", bn_BD: "খেলুন",
                de_DE: "Spielen", es_ES: "Jugar", id_ID: "Main", pt_PT: "Jogar",
                tr_TR: "Oyna", vi_VN: "Chơi", ar_AE: "العب", hi_IN: "खेलें",
                th_TH: "เล่น", ja_JP: "プレイ", ko_KR: "플레이", zh_CN: "开始",
                fil_PH: "Maglaro", ur_PK: "کھیلیں", fa_IR: "بازی", ms_MY: "Main",
                ka_GE: "თამაში", hy_AM: "Խաղալ");

            Row("slot.key_level_down",
                en_US: "Lower bet level", ru_RU: "Уровень ставки ниже", fr_FR: "Niveau de mise inférieur", bn_BD: "নিম্ন বাজি স্তর",
                de_DE: "Niedrigere Stufe", es_ES: "Nivel de apuesta inferior", id_ID: "Level taruhan lebih rendah", pt_PT: "Nível de aposta abaixo",
                tr_TR: "Daha düşük bahis seviyesi", vi_VN: "Mức cược thấp hơn", ar_AE: "مستوى رهان أقل", hi_IN: "कम दांव स्तर",
                th_TH: "ระดับเดิมพันต่ำลง", ja_JP: "ベットレベルを下げる", ko_KR: "베팅 단계 낮추기", zh_CN: "降低投注档位",
                fil_PH: "Mas mababang antas ng taya", ur_PK: "کم شرط کی سطح", fa_IR: "سطح شرط پایین‌تر", ms_MY: "Tahap pertaruhan lebih rendah",
                ka_GE: "დაბალი ფსონის დონე", hy_AM: "Ցածր խաղադրույքի մակարդակ");

            Row("slot.key_level_up",
                en_US: "Higher bet level", ru_RU: "Уровень ставки выше", fr_FR: "Niveau de mise supérieur", bn_BD: "উচ্চ বাজি স্তর",
                de_DE: "Höhere Stufe", es_ES: "Nivel de apuesta superior", id_ID: "Level taruhan lebih tinggi", pt_PT: "Nível de aposta acima",
                tr_TR: "Daha yüksek bahis seviyesi", vi_VN: "Mức cược cao hơn", ar_AE: "مستوى رهان أعلى", hi_IN: "उच्च दांव स्तर",
                th_TH: "ระดับเดิมพันสูงขึ้น", ja_JP: "ベットレベルを上げる", ko_KR: "베팅 단계 높이기", zh_CN: "提高投注档位",
                fil_PH: "Mas mataas na antas ng taya", ur_PK: "زیادہ شرط کی سطح", fa_IR: "سطح شرط بالاتر", ms_MY: "Tahap pertaruhan lebih tinggi",
                ka_GE: "მაღალი ფსონის დონე", hy_AM: "Բարձր խաղադրույքի մակարդակ");

            Row("slot.all_in",
                en_US: "All in?", ru_RU: "Ва-банк?", fr_FR: "Tapis ?", bn_BD: "সব বাজি?",
                de_DE: "Alles setzen?", es_ES: "¿Todo?", id_ID: "Semua?", pt_PT: "Tudo?",
                tr_TR: "Hepsi mi?", vi_VN: "Cược tất cả?", ar_AE: "الكل؟", hi_IN: "सब कुछ?",
                th_TH: "หมดหน้าตัก?", ja_JP: "オールイン？", ko_KR: "올인?", zh_CN: "全部押上？",
                fil_PH: "Lahat na?", ur_PK: "سب کچھ؟", fa_IR: "همه؟", ms_MY: "Semua?",
                ka_GE: "ვა-ბანკი?", hy_AM: "Ամբողջը՞");

            Row("slot.yes",
                en_US: "Yes", ru_RU: "Да", fr_FR: "Oui", bn_BD: "হ্যাঁ",
                de_DE: "Ja", es_ES: "Sí", id_ID: "Ya", pt_PT: "Sim",
                tr_TR: "Evet", vi_VN: "Có", ar_AE: "نعم", hi_IN: "हाँ",
                th_TH: "ใช่", ja_JP: "はい", ko_KR: "예", zh_CN: "是",
                fil_PH: "Oo", ur_PK: "ہاں", fa_IR: "بله", ms_MY: "Ya",
                ka_GE: "კი", hy_AM: "Այո");

            Row("slot.no",
                en_US: "No", ru_RU: "Нет", fr_FR: "Non", bn_BD: "না",
                de_DE: "Nein", es_ES: "No", id_ID: "Tidak", pt_PT: "Não",
                tr_TR: "Hayır", vi_VN: "Không", ar_AE: "لا", hi_IN: "नहीं",
                th_TH: "ไม่", ja_JP: "いいえ", ko_KR: "아니요", zh_CN: "否",
                fil_PH: "Hindi", ur_PK: "نہیں", fa_IR: "خیر", ms_MY: "Tidak",
                ka_GE: "არა", hy_AM: "Ոչ");

            Row("slot.free_spins",
                en_US: "Free spins", ru_RU: "Фриспины", fr_FR: "Free spins", bn_BD: "ফ্রিস্পিন",
                de_DE: "Freispiele", es_ES: "Giros gratis", id_ID: "Putaran gratis", pt_PT: "Rodadas grátis",
                tr_TR: "Ücretsiz döndürmeler", vi_VN: "Vòng quay miễn phí", ar_AE: "دورات مجانية", hi_IN: "फ्री स्पिन",
                th_TH: "ฟรีสปิน", ja_JP: "フリースピン", ko_KR: "무료 스핀", zh_CN: "免费旋转",
                fil_PH: "Libreng spin", ur_PK: "مفت اسپنز", fa_IR: "چرخش رایگان", ms_MY: "Putaran percuma",
                ka_GE: "უფასო ტრიალები", hy_AM: "Անվճար պտույտներ");

            Row("slot.fs_assigned",
                en_US: "You have free spins to play", ru_RU: "У вас есть фриспины", fr_FR: "Vous avez des free spins à jouer", bn_BD: "আপনার খেলার জন্য ফ্রিস্পিন আছে",
                de_DE: "Du hast Freispiele", es_ES: "Tienes giros gratis para jugar", id_ID: "Anda punya putaran gratis", pt_PT: "Tens rodadas grátis para jogar",
                tr_TR: "Oynayabileceğiniz ücretsiz döndürmeler var", vi_VN: "Bạn có vòng quay miễn phí", ar_AE: "لديك دورات مجانية للعب", hi_IN: "आपके पास खेलने के लिए फ्री स्पिन हैं",
                th_TH: "คุณมีฟรีสปินให้เล่น", ja_JP: "フリースピンがあります", ko_KR: "사용할 수 있는 무료 스핀이 있습니다", zh_CN: "您有免费旋转可用",
                fil_PH: "May libreng spin ka", ur_PK: "آپ کے پاس کھیلنے کے لیے مفت اسپنز ہیں", fa_IR: "شما چرخش رایگان دارید", ms_MY: "Anda ada putaran percuma",
                ka_GE: "თქვენ გაქვთ უფასო ტრიალები", hy_AM: "Դուք ունեք անվճար պտույտներ");

            Row("slot.fs_until",
                en_US: "Valid until {0}", ru_RU: "Действуют до {0}", fr_FR: "Valables jusqu'au {0}", bn_BD: "{0} পর্যন্ত বৈধ",
                de_DE: "Gültig bis {0}", es_ES: "Válidos hasta {0}", id_ID: "Berlaku hingga {0}", pt_PT: "Válidas até {0}",
                tr_TR: "{0} tarihine kadar geçerli", vi_VN: "Có hiệu lực đến {0}", ar_AE: "صالحة حتى {0}", hi_IN: "{0} तक मान्य",
                th_TH: "ใช้ได้ถึง {0}", ja_JP: "{0} まで有効", ko_KR: "{0}까지 유효", zh_CN: "有效期至 {0}",
                fil_PH: "May bisa hanggang {0}", ur_PK: "{0} تک کارآمد", fa_IR: "معتبر تا {0}", ms_MY: "Sah sehingga {0}",
                ka_GE: "მოქმედებს {0}-მდე", hy_AM: "Վավեր է մինչև {0}");

            Row("slot.skip",
                en_US: "Skip", ru_RU: "Пропустить", fr_FR: "Passer", bn_BD: "এড়িয়ে যান",
                de_DE: "Überspringen", es_ES: "Omitir", id_ID: "Lewati", pt_PT: "Ignorar",
                tr_TR: "Atla", vi_VN: "Bỏ qua", ar_AE: "تخطّي", hi_IN: "छोड़ें",
                th_TH: "ข้าม", ja_JP: "スキップ", ko_KR: "건너뛰기", zh_CN: "跳过",
                fil_PH: "Laktawan", ur_PK: "چھوڑیں", fa_IR: "رد کردن", ms_MY: "Langkau",
                ka_GE: "გამოტოვება", hy_AM: "Բաց թողնել");

            Row("slot.fs_over",
                en_US: "Free spins are over", ru_RU: "Фриспины закончились", fr_FR: "Free spins terminés", bn_BD: "ফ্রিস্পিন শেষ",
                de_DE: "Freispiele beendet", es_ES: "Se acabaron los giros gratis", id_ID: "Putaran gratis selesai", pt_PT: "As rodadas grátis acabaram",
                tr_TR: "Ücretsiz döndürmeler bitti", vi_VN: "Đã hết vòng quay miễn phí", ar_AE: "انتهت الدورات المجانية", hi_IN: "फ्री स्पिन समाप्त",
                th_TH: "ฟรีสปินหมดแล้ว", ja_JP: "フリースピン終了", ko_KR: "무료 스핀 종료", zh_CN: "免费旋转已结束",
                fil_PH: "Tapos na ang libreng spin", ur_PK: "مفت اسپنز ختم ہو گئے", fa_IR: "چرخش‌های رایگان تمام شد", ms_MY: "Putaran percuma tamat",
                ka_GE: "უფასო ტრიალები დასრულდა", hy_AM: "Անվճար պտույտներն ավարտվեցին");

            Row("slot.fs_total",
                en_US: "Total win", ru_RU: "Общий выигрыш", fr_FR: "Gain total", bn_BD: "মোট জয়",
                de_DE: "Gesamtgewinn", es_ES: "Ganancia total", id_ID: "Total kemenangan", pt_PT: "Prémio total",
                tr_TR: "Toplam kazanç", vi_VN: "Tổng thắng", ar_AE: "إجمالي الربح", hi_IN: "कुल जीत",
                th_TH: "ชนะรวม", ja_JP: "合計の勝ち", ko_KR: "총 당첨금", zh_CN: "总赢奖",
                fil_PH: "Kabuuang panalo", ur_PK: "کل جیت", fa_IR: "مجموع برد", ms_MY: "Jumlah kemenangan",
                ka_GE: "ჯამური მოგება", hy_AM: "Ընդհանուր շահում");

            Row("slot.ok",
                en_US: "OK", ru_RU: "ОК", fr_FR: "OK", bn_BD: "ঠিক আছে",
                de_DE: "OK", es_ES: "Aceptar", id_ID: "OK", pt_PT: "OK",
                tr_TR: "Tamam", vi_VN: "OK", ar_AE: "حسنًا", hi_IN: "ठीक है",
                th_TH: "ตกลง", ja_JP: "OK", ko_KR: "확인", zh_CN: "确定",
                fil_PH: "OK", ur_PK: "ٹھیک ہے", fa_IR: "باشه", ms_MY: "OK",
                ka_GE: "კარგი", hy_AM: "Լավ");

            Row("slot.fs_gone",
                en_US: "Your free spins are no longer available", ru_RU: "Ваши фриспины больше недоступны", fr_FR: "Vos free spins ne sont plus disponibles", bn_BD: "আপনার ফ্রিস্পিন আর উপলব্ধ নেই",
                de_DE: "Deine Freispiele sind nicht mehr verfügbar", es_ES: "Tus giros gratis ya no están disponibles", id_ID: "Putaran gratis Anda sudah tidak tersedia", pt_PT: "As tuas rodadas grátis já não estão disponíveis",
                tr_TR: "Ücretsiz döndürmeleriniz artık kullanılamıyor", vi_VN: "Vòng quay miễn phí của bạn không còn", ar_AE: "لم تعد دوراتك المجانية متاحة", hi_IN: "आपके फ्री स्पिन अब उपलब्ध नहीं हैं",
                th_TH: "ฟรีสปินของคุณใช้ไม่ได้แล้ว", ja_JP: "フリースピンは利用できなくなりました", ko_KR: "무료 스핀을 더 이상 사용할 수 없습니다", zh_CN: "您的免费旋转已不可用",
                fil_PH: "Hindi na magagamit ang iyong libreng spin", ur_PK: "آپ کے مفت اسپنز اب دستیاب نہیں", fa_IR: "چرخش‌های رایگان شما دیگر در دسترس نیست", ms_MY: "Putaran percuma anda tidak lagi tersedia",
                ka_GE: "თქვენი უფასო ტრიალები აღარ არის ხელმისაწვდომი", hy_AM: "Ձեր անվճար պտույտներն այլևս հասանելի չեն");

            Row("slot.fs_battle",
                en_US: "You have battle free spins", ru_RU: "У вас есть боевые фриспины", fr_FR: "Vous avez des free spins de bataille", bn_BD: "আপনার ব্যাটল ফ্রিস্পিন আছে",
                de_DE: "Du hast Battle-Freispiele", es_ES: "Tienes giros gratis de batalla", id_ID: "Anda punya putaran gratis pertarungan", pt_PT: "Tens rodadas grátis de batalha",
                tr_TR: "Savaş ücretsiz döndürmeleriniz var", vi_VN: "Bạn có vòng quay miễn phí từ trận đấu", ar_AE: "لديك دورات مجانية للمعركة", hi_IN: "आपके पास बैटल फ्री स्पिन हैं",
                th_TH: "คุณมีฟรีสปินจากการต่อสู้", ja_JP: "バトルのフリースピンがあります", ko_KR: "배틀 무료 스핀이 있습니다", zh_CN: "您有对战免费旋转",
                fil_PH: "May libreng spin ka sa laban", ur_PK: "آپ کے پاس مقابلے کے مفت اسپنز ہیں", fa_IR: "شما چرخش رایگان نبرد دارید", ms_MY: "Anda ada putaran percuma pertempuran",
                ka_GE: "თქვენ გაქვთ ბრძოლის უფასო ტრიალები", hy_AM: "Դուք ունեք մարտի անվճար պտույտներ");

            Row("slot.auto",
                en_US: "Auto", ru_RU: "Авто", fr_FR: "Auto", bn_BD: "অটো",
                de_DE: "Auto", es_ES: "Auto", id_ID: "Otomatis", pt_PT: "Auto",
                tr_TR: "Oto", vi_VN: "Tự động", ar_AE: "تلقائي", hi_IN: "ऑटो",
                th_TH: "ออโต้", ja_JP: "オート", ko_KR: "자동", zh_CN: "自动",
                fil_PH: "Auto", ur_PK: "آٹو", fa_IR: "خودکار", ms_MY: "Auto",
                ka_GE: "ავტო", hy_AM: "Ավտո");

            Row("slot.auto_start",
                en_US: "Start auto", ru_RU: "Запустить авто", fr_FR: "Lancer l'auto", bn_BD: "অটো চালু করুন",
                de_DE: "Auto starten", es_ES: "Iniciar auto", id_ID: "Mulai otomatis", pt_PT: "Iniciar auto",
                tr_TR: "Otomatiği başlat", vi_VN: "Bắt đầu tự động", ar_AE: "بدء التلقائي", hi_IN: "ऑटो शुरू करें",
                th_TH: "เริ่มออโต้", ja_JP: "オート開始", ko_KR: "자동 시작", zh_CN: "开始自动",
                fil_PH: "Simulan ang auto", ur_PK: "آٹو شروع کریں", fa_IR: "شروع خودکار", ms_MY: "Mula auto",
                ka_GE: "ავტოს დაწყება", hy_AM: "Սկսել ավտոն");

            Row("slot.stop",
                en_US: "Stop", ru_RU: "Стоп", fr_FR: "Arrêt", bn_BD: "থামান",
                de_DE: "Stopp", es_ES: "Parar", id_ID: "Berhenti", pt_PT: "Parar",
                tr_TR: "Durdur", vi_VN: "Dừng", ar_AE: "إيقاف", hi_IN: "रोकें",
                th_TH: "หยุด", ja_JP: "停止", ko_KR: "정지", zh_CN: "停止",
                fil_PH: "Ihinto", ur_PK: "روکیں", fa_IR: "توقف", ms_MY: "Henti",
                ka_GE: "შეჩერება", hy_AM: "Կանգ");

            Row("slot.loss",
                en_US: "Loss", ru_RU: "Проигрыш", fr_FR: "Perte", bn_BD: "পরাজয়",
                de_DE: "Verlust", es_ES: "Pérdida", id_ID: "Kalah", pt_PT: "Perda",
                tr_TR: "Kayıp", vi_VN: "Thua", ar_AE: "خسارة", hi_IN: "हार",
                th_TH: "แพ้", ja_JP: "負け", ko_KR: "패배", zh_CN: "输",
                fil_PH: "Talo", ur_PK: "ہار", fa_IR: "باخت", ms_MY: "Kalah",
                ka_GE: "წაგება", hy_AM: "Պարտություն");

            Row("slot.win",
                en_US: "Win", ru_RU: "Выигрыш", fr_FR: "Gain", bn_BD: "জয়",
                de_DE: "Gewinn", es_ES: "Ganancia", id_ID: "Menang", pt_PT: "Ganho",
                tr_TR: "Kazanç", vi_VN: "Thắng", ar_AE: "ربح", hi_IN: "जीत",
                th_TH: "ชนะ", ja_JP: "勝ち", ko_KR: "승리", zh_CN: "赢",
                fil_PH: "Panalo", ur_PK: "جیت", fa_IR: "برد", ms_MY: "Menang",
                ka_GE: "მოგება", hy_AM: "Շահում");

            Row("slot.reset",
                en_US: "Reset", ru_RU: "Сброс", fr_FR: "Initiale", bn_BD: "রিসেট",
                de_DE: "Zurück", es_ES: "Inicial", id_ID: "Awal", pt_PT: "Inicial",
                tr_TR: "Sıfırla", vi_VN: "Đặt lại", ar_AE: "إعادة", hi_IN: "रीसेट",
                th_TH: "รีเซ็ต", ja_JP: "リセット", ko_KR: "초기화", zh_CN: "重置",
                fil_PH: "I-reset", ur_PK: "ری سیٹ", fa_IR: "بازنشانی", ms_MY: "Semula",
                ka_GE: "საწყისი", hy_AM: "Սկզբնական");

            Row("slot.every",
                en_US: "Every", ru_RU: "Каждый", fr_FR: "Tous les", bn_BD: "প্রতি",
                de_DE: "Alle", es_ES: "Cada", id_ID: "Setiap", pt_PT: "Cada",
                tr_TR: "Her", vi_VN: "Mỗi", ar_AE: "كل", hi_IN: "हर",
                th_TH: "ทุก", ja_JP: "毎", ko_KR: "매", zh_CN: "每",
                fil_PH: "Bawat", ur_PK: "ہر", fa_IR: "هر", ms_MY: "Setiap",
                ka_GE: "ყოველი", hy_AM: "Ամեն");

            Row("slot.streak",
                en_US: "Streak", ru_RU: "Серия", fr_FR: "Série", bn_BD: "পরপর",
                de_DE: "In Folge", es_ES: "Seguidas", id_ID: "Beruntun", pt_PT: "Seguidas",
                tr_TR: "Üst üste", vi_VN: "Liên tiếp", ar_AE: "متتالية", hi_IN: "लगातार",
                th_TH: "ติดต่อกัน", ja_JP: "連続", ko_KR: "연속", zh_CN: "连续",
                fil_PH: "Sunod-sunod", ur_PK: "مسلسل", fa_IR: "پیاپی", ms_MY: "Berturut",
                ka_GE: "ზედიზედ", hy_AM: "Անընդմեջ");

            Row("slot.stop_if",
                en_US: "Stop if", ru_RU: "Остановить, если", fr_FR: "Arrêter si", bn_BD: "থামান যদি",
                de_DE: "Stoppen, wenn", es_ES: "Parar si", id_ID: "Berhenti jika", pt_PT: "Parar se",
                tr_TR: "Şu durumda durdur", vi_VN: "Dừng nếu", ar_AE: "إيقاف إذا", hi_IN: "रोकें यदि",
                th_TH: "หยุดเมื่อ", ja_JP: "停止条件", ko_KR: "정지 조건", zh_CN: "停止条件",
                fil_PH: "Ihinto kung", ur_PK: "روکیں اگر", fa_IR: "توقف اگر", ms_MY: "Henti jika",
                ka_GE: "შეჩერდეს, თუ", hy_AM: "Կանգնել, եթե");

            Row("slot.balance_under",
                en_US: "Balance under", ru_RU: "Баланс меньше", fr_FR: "Solde inférieur à", bn_BD: "ব্যালেন্স এর নিচে",
                de_DE: "Guthaben unter", es_ES: "Saldo por debajo de", id_ID: "Saldo di bawah", pt_PT: "Saldo abaixo de",
                tr_TR: "Bakiye altında", vi_VN: "Số dư dưới", ar_AE: "الرصيد أقل من", hi_IN: "शेष इससे कम",
                th_TH: "ยอดคงเหลือต่ำกว่า", ja_JP: "残高が下回る", ko_KR: "잔액 미만", zh_CN: "余额低于",
                fil_PH: "Balanse mas mababa sa", ur_PK: "بیلنس اس سے کم", fa_IR: "موجودی کمتر از", ms_MY: "Baki di bawah",
                ka_GE: "ბალანსი ნაკლებია", hy_AM: "Մնացորդը պակաս է");

            Row("slot.balance_over",
                en_US: "Balance over", ru_RU: "Баланс больше", fr_FR: "Solde supérieur à", bn_BD: "ব্যালেন্স এর উপরে",
                de_DE: "Guthaben über", es_ES: "Saldo por encima de", id_ID: "Saldo di atas", pt_PT: "Saldo acima de",
                tr_TR: "Bakiye üstünde", vi_VN: "Số dư trên", ar_AE: "الرصيد أكثر من", hi_IN: "शेष इससे अधिक",
                th_TH: "ยอดคงเหลือสูงกว่า", ja_JP: "残高が上回る", ko_KR: "잔액 초과", zh_CN: "余额高于",
                fil_PH: "Balanse mas mataas sa", ur_PK: "بیلنس اس سے زیادہ", fa_IR: "موجودی بیشتر از", ms_MY: "Baki di atas",
                ka_GE: "ბალანსი მეტია", hy_AM: "Մնացորդը գերազանցում է");

            Row("slot.bet_over",
                en_US: "Bet over", ru_RU: "Ставка больше", fr_FR: "Mise supérieure à", bn_BD: "বাজি এর উপরে",
                de_DE: "Einsatz über", es_ES: "Apuesta superior a", id_ID: "Taruhan di atas", pt_PT: "Aposta acima de",
                tr_TR: "Bahis üstünde", vi_VN: "Cược trên", ar_AE: "الرهان أكثر من", hi_IN: "दांव इससे अधिक",
                th_TH: "เดิมพันสูงกว่า", ja_JP: "ベット額が上回る", ko_KR: "베팅 금액 초과", zh_CN: "投注高于",
                fil_PH: "Taya mas mataas sa", ur_PK: "شرط اس سے زیادہ", fa_IR: "شرط بیشتر از", ms_MY: "Pertaruhan di atas",
                ka_GE: "ფსონი მეტია", hy_AM: "Խաղադրույքը գերազանցում է");

            Row("slot.bets",
                en_US: "Number of bets", ru_RU: "Количество ставок", fr_FR: "Nombre de mises", bn_BD: "বাজির সংখ্যা",
                de_DE: "Anzahl der Einsätze", es_ES: "Número de apuestas", id_ID: "Jumlah taruhan", pt_PT: "Número de apostas",
                tr_TR: "Bahis sayısı", vi_VN: "Số lần cược", ar_AE: "عدد الرهانات", hi_IN: "दांवों की संख्या",
                th_TH: "จำนวนครั้งที่เดิมพัน", ja_JP: "ベット回数", ko_KR: "베팅 횟수", zh_CN: "投注次数",
                fil_PH: "Bilang ng taya", ur_PK: "شرطوں کی تعداد", fa_IR: "تعداد شرط‌ها", ms_MY: "Bilangan pertaruhan",
                ka_GE: "ფსონების რაოდენობა", hy_AM: "Խաղադրույքների քանակը");

            Row("slot.auto_stopped",
                en_US: "Auto stopped: {0}", ru_RU: "Авто остановлено: {0}", fr_FR: "Auto arrêté : {0}", bn_BD: "অটো থেমেছে: {0}",
                de_DE: "Auto gestoppt: {0}", es_ES: "Auto detenido: {0}", id_ID: "Otomatis berhenti: {0}", pt_PT: "Auto parado: {0}",
                tr_TR: "Otomatik durdu: {0}", vi_VN: "Đã dừng tự động: {0}", ar_AE: "توقف التلقائي: {0}", hi_IN: "ऑटो रुका: {0}",
                th_TH: "ออโต้หยุดแล้ว: {0}", ja_JP: "オート停止: {0}", ko_KR: "자동 정지: {0}", zh_CN: "自动已停止：{0}",
                fil_PH: "Huminto ang auto: {0}", ur_PK: "آٹو رک گیا: {0}", fa_IR: "خودکار متوقف شد: {0}", ms_MY: "Auto dihentikan: {0}",
                ka_GE: "ავტო შეჩერდა: {0}", hy_AM: "Ավտոն կանգնեց՝ {0}");

            Row("slot.no_funds",
                en_US: "Insufficient funds", ru_RU: "Недостаточно средств", fr_FR: "Fonds insuffisants", bn_BD: "পর্যাপ্ত তহবিল নেই",
                de_DE: "Unzureichendes Guthaben", es_ES: "Fondos insuficientes", id_ID: "Dana tidak cukup", pt_PT: "Fundos insuficientes",
                tr_TR: "Yetersiz bakiye", vi_VN: "Không đủ số dư", ar_AE: "رصيد غير كافٍ", hi_IN: "अपर्याप्त शेष",
                th_TH: "ยอดเงินไม่พอ", ja_JP: "残高不足", ko_KR: "잔액 부족", zh_CN: "余额不足",
                fil_PH: "Kulang ang pondo", ur_PK: "ناکافی بیلنس", fa_IR: "موجودی ناکافی", ms_MY: "Dana tidak mencukupi",
                ka_GE: "არასაკმარისი თანხა", hy_AM: "Անբավարար միջոցներ");

            Row("slot.balance",
                en_US: "Balance", ru_RU: "Баланс", fr_FR: "Solde", bn_BD: "ব্যালেন্স",
                de_DE: "Guthaben", es_ES: "Saldo", id_ID: "Saldo", pt_PT: "Saldo",
                tr_TR: "Bakiye", vi_VN: "Số dư", ar_AE: "الرصيد", hi_IN: "शेष",
                th_TH: "ยอดคงเหลือ", ja_JP: "残高", ko_KR: "잔액", zh_CN: "余额",
                fil_PH: "Balanse", ur_PK: "بیلنس", fa_IR: "موجودی", ms_MY: "Baki",
                ka_GE: "ბალანსი", hy_AM: "Մնացորդ");

            Row("slot.bet_levels",
                en_US: "Bet levels", ru_RU: "Уровни ставок", fr_FR: "Niveaux de mise", bn_BD: "বাজির স্তর",
                de_DE: "Einsatzstufen", es_ES: "Niveles de apuesta", id_ID: "Level taruhan", pt_PT: "Níveis de aposta",
                tr_TR: "Bahis seviyeleri", vi_VN: "Mức cược", ar_AE: "مستويات الرهان", hi_IN: "दांव स्तर",
                th_TH: "ระดับเดิมพัน", ja_JP: "ベットレベル", ko_KR: "베팅 단계", zh_CN: "投注档位",
                fil_PH: "Mga antas ng taya", ur_PK: "شرط کی سطحیں", fa_IR: "سطوح شرط", ms_MY: "Tahap pertaruhan",
                ka_GE: "ფსონის დონეები", hy_AM: "Խաղադրույքի մակարդակներ");

            Row("slot.simple",
                en_US: "Simple", ru_RU: "Простой", fr_FR: "Simple", bn_BD: "সাধারণ",
                de_DE: "Einfach", es_ES: "Simple", id_ID: "Sederhana", pt_PT: "Simples",
                tr_TR: "Basit", vi_VN: "Đơn giản", ar_AE: "بسيط", hi_IN: "सरल",
                th_TH: "แบบง่าย", ja_JP: "シンプル", ko_KR: "간단", zh_CN: "简单",
                fil_PH: "Simple", ur_PK: "سادہ", fa_IR: "ساده", ms_MY: "Ringkas",
                ka_GE: "მარტივი", hy_AM: "Պարզ");

            Row("slot.advanced",
                en_US: "Advanced", ru_RU: "Расширенный", fr_FR: "Avancé", bn_BD: "উন্নত",
                de_DE: "Erweitert", es_ES: "Avanzado", id_ID: "Lanjutan", pt_PT: "Avançado",
                tr_TR: "Gelişmiş", vi_VN: "Nâng cao", ar_AE: "متقدم", hi_IN: "उन्नत",
                th_TH: "ขั้นสูง", ja_JP: "詳細", ko_KR: "고급", zh_CN: "高级",
                fil_PH: "Advanced", ur_PK: "ایڈوانس", fa_IR: "پیشرفته", ms_MY: "Lanjutan",
                ka_GE: "გაფართოებული", hy_AM: "Ընդլայնված");

            Row("slot.rounds",
                en_US: "Number of rounds", ru_RU: "Количество раундов", fr_FR: "Nombre de tours", bn_BD: "রাউন্ড সংখ্যা",
                de_DE: "Anzahl der Runden", es_ES: "Número de rondas", id_ID: "Jumlah putaran", pt_PT: "Número de rondas",
                tr_TR: "Tur sayısı", vi_VN: "Số vòng", ar_AE: "عدد الجولات", hi_IN: "राउंड की संख्या",
                th_TH: "จำนวนรอบ", ja_JP: "ラウンド数", ko_KR: "라운드 수", zh_CN: "回合数",
                fil_PH: "Bilang ng round", ur_PK: "راؤنڈز کی تعداد", fa_IR: "تعداد دور", ms_MY: "Bilangan pusingan",
                ka_GE: "რაუნდების რაოდენობა", hy_AM: "Ռաունդների քանակը");

            Row("slot.menu",
                en_US: "Menu", ru_RU: "Меню", fr_FR: "Menu", bn_BD: "মেনু",
                de_DE: "Menü", es_ES: "Menú", id_ID: "Menu", pt_PT: "Menu",
                tr_TR: "Menü", vi_VN: "Trình đơn", ar_AE: "القائمة", hi_IN: "मेन्यू",
                th_TH: "เมนู", ja_JP: "メニュー", ko_KR: "메뉴", zh_CN: "菜单",
                fil_PH: "Menu", ur_PK: "مینو", fa_IR: "منو", ms_MY: "Menu",
                ka_GE: "მენიუ", hy_AM: "Ցանկ");
        }

        /// <summary>Every key the package ships, in the order they are written above.</summary>
        public static IReadOnlyList<string> Keys => keys;

        /// <summary>The package's text for a key in one locale, with no fallback of its own -
        /// <see cref="Translator"/> does the falling back.</summary>
        public static bool Find(ELocale locale, string key, out string text)
        {
            if (byLocale.TryGetValue(locale, out var table) && table.TryGetValue(key, out var found))
            {
                text = found ?? string.Empty;
                return true;
            }

            text = string.Empty;
            return false;
        }

        // One key in every language there is. Every parameter is required, which is what keeps this file whole.
        private static void Row(
            string key,
            string en_US, string ru_RU, string fr_FR, string bn_BD,
            string de_DE, string es_ES, string id_ID, string pt_PT,
            string tr_TR, string vi_VN, string ar_AE, string hi_IN,
            string th_TH, string ja_JP, string ko_KR, string zh_CN,
            string fil_PH, string ur_PK, string fa_IR, string ms_MY,
            string ka_GE, string hy_AM)
        {
            keys.Add(key);

            Put(ELocale.en_US, key, en_US);
            Put(ELocale.ru_RU, key, ru_RU);
            Put(ELocale.fr_FR, key, fr_FR);
            Put(ELocale.bn_BD, key, bn_BD);
            Put(ELocale.de_DE, key, de_DE);
            Put(ELocale.es_ES, key, es_ES);
            Put(ELocale.id_ID, key, id_ID);
            Put(ELocale.pt_PT, key, pt_PT);
            Put(ELocale.tr_TR, key, tr_TR);
            Put(ELocale.vi_VN, key, vi_VN);
            Put(ELocale.ar_AE, key, ar_AE);
            Put(ELocale.hi_IN, key, hi_IN);
            Put(ELocale.th_TH, key, th_TH);
            Put(ELocale.ja_JP, key, ja_JP);
            Put(ELocale.ko_KR, key, ko_KR);
            Put(ELocale.zh_CN, key, zh_CN);
            Put(ELocale.fil_PH, key, fil_PH);
            Put(ELocale.ur_PK, key, ur_PK);
            Put(ELocale.fa_IR, key, fa_IR);
            Put(ELocale.ms_MY, key, ms_MY);
            Put(ELocale.ka_GE, key, ka_GE);
            Put(ELocale.hy_AM, key, hy_AM);
        }

        private static void Put(ELocale locale, string key, string text)
        {
            if (!byLocale.TryGetValue(locale, out var table))
                byLocale[locale] = table = new Dictionary<string, string>();

            table[key] = text;
        }
    }
}
