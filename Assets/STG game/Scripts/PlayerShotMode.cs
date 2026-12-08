// 一般射擊的方式：FullAuto = 按住連射 (Rio)；Volley = 半自動三連射，扣一下板機射完一組再等一段時間 (Toki)；
// Magazine = 彈匣 (Wakamo)：一發一發射，間隔、裝填、換彈由 PlayerMagazine 決定，子彈綠色貫穿
public enum PlayerShotMode
{
    FullAuto,
    Volley,
    Magazine,
}
