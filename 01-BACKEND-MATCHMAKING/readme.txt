จังหวะที่ 1: ตอนสั่งรันโปรแกรม (dotnet run)โปรแกรมจะเริ่มอ่านจากด้านล่างสุดของโปรเจกต์เพื่อเตรียมของทั้งหมดให้พร้อมก่อนเปิดรับ Request:01-BACKEND-MATCHMAKING.csproj — โหลดไลบรารีทั้งหมดที่ติดตั้งไว้ (Dapper, SqlClient, JwtBearer, Swagger)Properties/launchSettings.json — อ่านพอร์ตที่จะใช้รันบนเครื่อง (เช่น http://localhost:5xxx)Program.cs — จุดสตาร์ทหลัก ทำงานเรียงจากบนลงล่าง:อ่านไฟล์ appsettings.json เพื่อดึง DefaultConnection และ TokenKeyลงทะเบียนคลาสทั้งหมดเข้า Dependency Injection (DataContextDapper, AuthHelper, MatchmakingHelper และสร้าง BoundedCircularQueue 1 ก้อนเป็น Singleton)ตั้งค่าระบบตรวจบัตรผ่าน (AddAuthentication + AddJwtBearer)เปิดด่าน Middleware (UseAuthentication $\rightarrow$ UseAuthorization $\rightarrow$ MapControllers) แล้วจอดรอรับคำสั่ง   



จังหวะที่ 2: เมื่อผู้ใช้ยิง API สมัคร / ล็อกอิน (Auth Flow)สมมติหน้าบ้านยิง POST /Auth/Login พร้อมส่ง Email และ Password เข้ามา:Plaintext[Client] ──(JSON)──> Program.cs ──> AuthController.cs (ผ่านเพราะ [AllowAnonymous])
                                          │
                 ┌────────────────────────┼────────────────────────┐
                 ▼                        ▼                        ▼
            AuthDtos.cs         DataContextDapper.cs         AuthHelper.cs
     (รับ JSON เป็น LoginDto)    (ดึง Hash/Salt จาก SQL)    (บดรหัสเทียบ + สร้าง JWT)
                                                                   │
                                                                   ▼
                                                            appsettings.json
                                                       (อ่าน PasswordKey / TokenKey)
Program.cs รับ Request แล้วส่งต่อให้ Controllers/AuthController.csDtos/AuthDtos.cs แปลง JSON ที่ส่งมาเป็นออบเจกต์ UserForLoginDtoAuthController.cs เรียก Data/DataContextDapper.cs ไปดึง PasswordHash และ PasswordSalt จาก SQLAuthController.cs ส่งรหัสผ่านไปให้ Helpes/AuthHelper.cs บดเทียบ (โดยอ่าน PasswordKey จาก appsettings.json)ถ้ารหัสถูก AuthHelper.cs จะอ่าน TokenKey มาสร้าง JWT Token แล้วส่งกลับให้ Client ถือไว้เป็นบัตรผ่าน   




จังหวะที่ 3: เมื่อผู้ใช้ยิง API เข้าคิวและจับคู่ (Matchmaking Flow)สมมติหน้าบ้านยิง POST /Matchmaking/JoinQueue หรือ CreateMatch โดยแนบ JWT Token มาใน Header:Plaintext[Client] ──(Token + JSON)──> Program.cs (ด่านตรวจ JWT: UseAuthentication/Authorization)
                                  │ (ถ้าผ่าน)
                                  ▼
                       MatchmakingController.cs (มีป้าย [Authorize])
                                  │
        ┌─────────────────────────┼─────────────────────────┐
        ▼                         ▼                         ▼
 PlayerJoinDtos.cs      DataContextDapper.cs     BoundedCircularQueue.cs
 (รับ Name, MMR)        (บันทึก/อัปเดต SQL)       (เสียบหลัง / ดึงหน้า 10 คน)
                                  │                         │
                                  ▼                         ▼
                             Players.cs            MatchmakingHelper.cs
                        (โครงสร้างข้อมูลผู้เล่น)       (เกลี่ย MMR แบ่งทีม A/B)
                                                            │
                                                            ▼
                                                     MatchResultDto.cs
                                                  (แพ็กผลลัพธ์ส่งกลับ Client)
ด่านตรวจ (Program.cs): UseAuthentication() เอา TokenKey จาก appsettings.json มาตรวจลายเซ็น JWT ก่อน ถ้าปลอมหรือหมดอายุจะดีดกลับ 401 Unauthorized ทันทีไม่ให้เข้าถึง Controllerรับข้อมูล (MatchmakingController.cs + PlayerJoinDtos.cs): เมื่อผ่านด่าน [Authorize] ระบบจะรับ Name และ MMR เข้ามาลงฐานข้อมูล (DataContextDapper.cs + Players.cs): บันทึกผู้เล่นลง SQL Server แล้วคืนค่ากลับมาในรูปออบเจกต์ Playerจัดการคิว (BoundedCircularQueue.cs):ตอน JoinQueue $\rightarrow$ เรียก TryEnqueue เอา Player เสียบหลังคิว (วน Index ด้วย % 10)ตอน CreateMatch $\rightarrow$ เรียก TryDequeueMatch(10) ดึงหัวแถวออกมา 10 คนคำนวณและส่งกลับ (MatchmakingHelper.cs + MatchResultDto.cs): เอา 10 คนมาเกลี่ยค่าเฉลี่ย MMR แบ่งเป็นทีม A / B แล้วแพ็กใส่ MatchResultDto, สั่ง DataContextDapper อัปเดตสถานะใน SQL เป็น InMatch และส่ง JSON กลับไปให้ Client จบครบ 1 รอบครับ   สรุปหน้าที่แต่ละโฟลเดอร์แบบจำง่ายProgram.cs + appsettings.json = สวิตช์เปิดเครื่อง, ด่านตรวจบัตร และกล่องเก็บกุญแจลับControllers/ = พนักงานต้อนรับ (รับคำสั่งแล้วจ่ายงานต่อ ไม่คำนวณเอง)Dtos/ = กล่องพัสดุ (ห่อข้อมูลขาเข้า-ขาออก)Models/ = พิมพ์เขียวตารางใน SQLData/ = คนส่งของที่คุยกับ SQL ServerHelpes/ = ห้องเครื่อง / สมองกล (คำนวณคิว, แบ่งทีม, เข้ารหัส)
