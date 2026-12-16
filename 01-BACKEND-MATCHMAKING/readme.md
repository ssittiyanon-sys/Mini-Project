# คู่มือการสร้างระบบ Backend Matchmaking Web API ด้วย ASP.NET Core, Dapper, SQL Server และ JWT (ฉบับสมบูรณ์ตั้งแต่ศูนย์)

เอกสารฉบับนี้รวบรวมขั้นตอนการพัฒนาซอฟต์แวร์ฝั่ง Backend ตั้งแต่การสร้างโฟลเดอร์เปล่า, การตั้งค่าโปรเจกต์ `.NET`, การเลือกใช้ NuGet Packages, การออกแบบโครงสร้างสถาปัตยกรรม (Architecture), การวางตรรกะด้านโครงสร้างข้อมูลและอัลกอริทึม (Circular Queue & Balanced Matchmaking), ระบบความปลอดภัย (PBKDF2 & JWT Authentication) ไปจนถึงลำดับการทำงานจริงของระบบ (Request Lifecycle)

---

## บทที่ 1: การเริ่มต้นโปรเจกต์จากโฟลเดอร์เปล่า (Project Initialization)

การสร้างโปรเจกต์ ASP.NET Core Web API ไม่จำเป็นต้องกดผ่านหน้าต่าง Wizard ของ Visual Studio เสมอไป การใช้ **Command Line Interface (CLI)** ผ่าน Terminal ช่วยให้เราเข้าใจโครงสร้างไฟล์ที่เกิดขึ้นจริงได้ชัดเจนกว่า

### 1.1 สร้างโฟลเดอร์และเปิด Terminal
สร้างโฟลเดอร์เปล่าสำหรับเก็บโปรเจกต์ เช่น `01-BACKEND-MATCHMAKING` จากนั้นเปิด Terminal (PowerShell, Command Prompt หรือ Terminal ใน VS Code) แล้วเข้าไปในโฟลเดอร์นั้น:

```bash
mkdir 01-BACKEND-MATCHMAKING
cd 01-BACKEND-MATCHMAKING
```

### 1.2 เปลี่ยนโฟลเดอร์เปล่าให้เป็นโปรเจกต์ `.csproj`
รันคำสั่งต่อไปนี้เพื่อสร้างโครงสร้างมาตรฐานของ Web API:

```bash
dotnet new webapi --use-controllers
```

**ทำไมต้องเติม `--use-controllers`?**
ตั้งแต่ .NET 8 เป็นต้นมา ค่าเริ่มต้นของ `dotnet new webapi` จะสร้างเป็นแบบ *Minimal API* (เขียนทุกอย่างรวมใน `Program.cs` โดยไม่มีโฟลเดอร์ `Controllers`) การเติม `--use-controllers` จะสั่งให้ .NET สร้างโฟลเดอร์ `Controllers/` และลงทะเบียน `builder.Services.AddControllers()` รวมถึง `app.MapControllers()` มาให้พร้อมใช้งานตามรูปแบบมาตรฐานองค์กร (Enterprise Standard)

### 1.3 ไฟล์สำคัญที่ `.NET` สร้างมาให้โดยอัตโนมัติ
เมื่อรันคำสั่งเสร็จ จะพบไฟล์หลักดังนี้:
1. **`01-BACKEND-MATCHMAKING.csproj`**: ไฟล์ XML ที่ทำหน้าที่เป็น "ใบรายการคุมโปรเจกต์" ระบุเวอร์ชันของ .NET (เช่น `net8.0` หรือ `net10.0`), การตั้งค่าคอมไพเลอร์ และรายชื่อแพ็กเกจ (NuGet Packages) ทั้งหมดที่ติดตั้ง
2. **`Program.cs`**: จุดเริ่มต้นการทำงานของโปรแกรม (Entry Point) ทำหน้าที่ตั้งค่า Services (Dependency Injection) และกำหนดท่อลำเลียงคำขอ (Middleware Pipeline)
3. **`appsettings.json`**: ไฟล์เก็บค่าการตั้งค่าของแอปพลิเคชัน เช่น Connection String สำหรับต่อฐานข้อมูล และกุญแจลับ (Secret Keys)
4. **`Properties/launchSettings.json`**: ไฟล์ตั้งค่าสภาพแวดล้อมตอนรันทดสอบบนเครื่องตัวเอง (Development) เช่น หมายเลขพอร์ต `http://localhost:5xxx`

---

## บทที่ 2: การติดตั้ง NuGet Packages และหน้าที่ของแต่ละตัว

โปรเจกต์เปล่าที่สร้างขึ้นยังไม่สามารถคุยกับ SQL Server หรือตรวจบัตรผ่าน JWT ได้ เราจึงต้องติดตั้งไลบรารีเสริมผ่านระบบ **NuGet** ด้วยคำสั่ง `dotnet add package`:

```bash
dotnet add package Dapper
dotnet add package Microsoft.Data.SqlClient
dotnet add package Swashbuckle.AspNetCore
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
```

### ตารางสรุปหน้าที่ของแต่ละ Package

| ชื่อ Package | หน้าที่หลักและการนำไปใช้งาน | ทำไมถึงเลือกใช้ตัวนี้ |
| :--- | :--- | :--- |
| **`Microsoft.Data.SqlClient`** | ไดรเวอร์ (Driver) สำหรับเปิดท่อเชื่อมต่อ (Connection) ระหว่างโค้ด C# กับฐานข้อมูล Microsoft SQL Server | เป็นไดรเวอร์มาตรฐานอย่างเป็นทางการของ Microsoft ที่รองรับฟีเจอร์ความปลอดภัยและประสิทธิภาพสูงสุดใน .NET ยุคใหม่ |
| **`Dapper`** | Micro-ORM (Object-Relational Mapper) ที่ช่วยแปลงผลลัพธ์จากคำสั่ง SQL (Rows/Columns) ให้กลายเป็น C# Object (`Player`, `User`) โดยอัตโนมัติ | ทำงานเร็วมาก (ใกล้เคียง ADO.NET เพียวๆ), ยืดหยุ่นสูงเพราะเราเขียนคำสั่ง SQL เองได้ 100%, และรองรับ `DynamicParameters` เพื่อป้องกัน SQL Injection |
| **`Swashbuckle.AspNetCore`** | ตัวสร้างหน้าเอกสาร API แบบโต้ตอบได้ (**Swagger UI**) โดยอ่านจาก Controller และ DTO ในโค้ดเราอัตโนมัติ | ทำให้เราสามารถทดสอบยิง API (`GET`, `POST`) ผ่านเบราว์เซอร์ได้ทันทีโดยไม่ต้องเขียนหน้าบ้าน (Frontend) มารอก่อน |
| **`Microsoft.AspNetCore.Authentication.JwtBearer`** | ระบบ Middleware สำหรับอ่านและตรวจสอบความถูกต้องของ **JWT (JSON Web Token)** ที่แนบมากับ HTTP Header | ช่วยให้เราสามารถแปะป้าย `[Authorize]` บน Controller เพื่อล็อกสิทธิ์การเข้าถึง API ได้อย่างปลอดภัยและเป็นมาตรฐานสากล |

*วิธีตรวจสอบหลังติดตั้ง:* เปิดไฟล์ `01-BACKEND-MATCHMAKING.csproj` จะต้องเห็นแท็ก `<PackageReference>` ครบทั้ง 4 ตัว

---

## บทที่ 3: การออกแบบฐานข้อมูล (SQL Server) และไฟล์ตั้งค่า (`appsettings.json`)

ก่อนเขียนโค้ด C# เราต้องออกแบบโครงสร้างข้อมูลใน SQL Server ให้ชัดเจน โดยระบบนี้แบ่งออกเป็น 2 ตารางหลัก คือ ตารางเก็บข้อมูลยืนยันตัวตน (`Auth`) และตารางเก็บข้อมูลผู้เล่นที่เข้าคิว (`Players`)

### 3.1 สคริปต์ SQL สำหรับสร้างตาราง

```sql
-- 1. ตารางเก็บข้อมูลบัญชีผู้ใช้ (เก็บรหัสผ่านแบบ Hash + Salt เท่านั้น ห้ามเก็บ Plain Text)
CREATE TABLE Auth (
    Email NVARCHAR(100) PRIMARY KEY,
    PasswordHash VARBINARY(MAX) NOT NULL,
    PasswordSalt VARBINARY(MAX) NOT NULL
);

-- 2. ตารางเก็บข้อมูลผู้เล่นและสถานะการเข้าคิว Matchmaking
CREATE TABLE Players (
    PlayerId INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(50) NOT NULL,
    MMR INT NOT NULL,                          -- คะแนนฝีมือ (Matchmaking Rating)
    Status NVARCHAR(20) NOT NULL DEFAULT 'InQueue', -- 'InQueue', 'InMatch'
    QueuedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);
```

### 3.2 การตั้งค่า `appsettings.json`
กำหนด Connection String และกุญแจลับสำหรับระบบ Auth ในไฟล์ `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=DotNetCourseDatabase;Trusted_Connection=true;TrustServerCertificate=true;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "AppSettings": {
    "PasswordKey": "My-Super-Secret-Password-Key-For-PBKDF2-Hashing-2026!",
    "TokenKey": "My-Ultra-Long-Secret-Token-Key-Must-Be-At-Least-64-Characters-Long-For-HMAC-SHA512-Signing!"
  }
}
```

> **ข้อควรระวังระดับวิกฤต (Critical Rule):**
> ค่า `TokenKey` **ต้องมีความยาวอย่างน้อย 64 ตัวอักษร (512 bits)** หากตั้งสั้นเกินไป (เช่น 15 ตัวอักษร) เมื่อเรียกใช้อัลกอริทึม `SecurityAlgorithms.HmacSha512Signature` ใน .NET 8+ ระบบจะโยน `ArgumentOutOfRangeException` และทำงานต่อไม่ได้ทันที

---

## บทที่ 4: การออกแบบสถาปัตยกรรมโฟลเดอร์ (Clean Modular Structure)

เพื่อไม่ให้โค้ดทั้งหมดไปกองรวมกันในไฟล์เดียวจนอ่านและแก้ไขยาก เราจึงแยกหน้าที่ของไฟล์ `.cs` ตามหลักการ **Separation of Concerns (แยกความรับผิดชอบ)** ดังนี้:

```text
01-BACKEND-MATCHMAKING/
├── Models/                     # พิมพ์เขียวที่หน้าตาตรงกับตารางใน SQL 100%
│   └── Player.cs
├── Dtos/                       # Data Transfer Objects: กล่องห่อข้อมูลขาเข้า-ขาออก
│   ├── AuthDtos.cs
│   ├── PlayerJoinDto.cs
│   └── MatchResultDto.cs
├── Data/                       # ชั้นเชื่อมต่อฐานข้อมูล (Data Access Layer)
│   └── DataContextDapper.cs
├── Helpers/                    # ชั้นตรรกะและอัลกอริทึม (Business Logic & Utilities)
│   ├── AuthHelper.cs
│   ├── BoundedCircularQueue.cs
│   └── MatchmakingHelper.cs
├── Controllers/                # ชั้นรับคำขอ HTTP (API Endpoints)
│   ├── AuthController.cs
│   └── MatchmakingController.cs
├── appsettings.json            # การตั้งค่าและกุญแจลับ
└── Program.cs                  # จุดสตาร์ทและตั้งค่า Dependency Injection / Middleware
```

**ทำไมต้องแยก `Models` ออกจาก `Dtos`?**
* **`Models`** แทนโครงสร้างจริงในฐานข้อมูล (เช่น `Player` มี `PlayerId`, `Status`, `QueuedAt`)
* **`Dtos`** แทนข้อมูลที่อนุญาตให้ฝั่ง Client ส่งเข้ามาหรือรับออกไป (เช่น ตอนกดเข้าคิว Client ส่งมาแค่ `Name` กับ `MMR` ผ่าน `PlayerJoinDto` ไม่ควรส่ง `PlayerId` หรือ `Status` มาเอง เพื่อป้องกันการปลอมแปลงข้อมูล)

---

## บทที่ 5: เจาะลึกวิธีคิดและ Logic ของระบบ (Core Algorithms & Security)

ส่วนนี้คือหัวใจสำคัญที่สุดของระบบ แบ่งออกเป็น 3 เรื่องหลัก คือ โครงสร้างคิววงกลม, อัลกอริทึมแบ่งทีมสมดุล และระบบยืนยันตัวตน

### 5.1 วิธีคิดของ Bounded Circular Queue (คิววงกลมจำกัดขนาด)

#### ปัญหาที่ต้องแก้:
สมมติมีผู้เล่น 100 คนกดปุ่ม "หาห้อง" ในเวลาไล่เลี่ยกัน แต่เราต้องการจำกัดคิวรอไว้ที่ **10 คน** เพื่อไม่ให้หน่วยความจำ (RAM) ของเซิร์ฟเวอร์เต็ม และต้องการให้ระบบทำงานแบบ **FIFO (First-In, First-Out)** คือ "มาก่อน-ได้เล่นก่อน"

#### ทำไมต้องใช้ "คิววงกลม" (Circular) แทน Array ธรรมดา?
หากใช้ Array ขนาด 10 ช่องแบบธรรมดา เมื่อดึงคนแรก (Index `0`) ออกไปทำงาน เรามี 2 ทางเลือก:
1. **ขยับคนทั้งหมดไปทางซ้าย 1 ช่อง:** หากคิวมีขนาดใหญ่ การวนลูปย้ายข้อมูลทุกครั้งจะใช้เวลา $O(n)$ ซึ่งช้ามาก
2. **ใช้ตัวชี้ `_front` และ `_rear` วนเป็นวงกลม:** เราไม่ต้องย้ายข้อมูลใน Array เลย แค่เลื่อนตัวเลข Index ไปข้างหน้า เมื่อชนขอบขวาให้วนกลับไป Index `0` ทันที ทำให้ทั้งการใส่ (`Enqueue`) และดึงออก (`Dequeue`) ใช้เวลาคงที่ **$O(1)$** เสมอ

#### คณิตศาสตร์เบื้องหลัง Modulo (`%`):
สูตรหัวใจสำคัญคือ:
```csharp
_rear = (_rear + 1) % _capacity;
_front = (_front + 1) % _capacity;
```
เครื่องหมาย `%` คือการหารเอาเศษ เมื่อ `_capacity = 10` (มีช่อง Index `0` ถึง `9`):
* เมื่อ `_rear = 8` $\rightarrow$ `(8 + 1) % 10` = `9`
* เมื่อ `_rear = 9` (ชนขอบ!) $\rightarrow$ `(9 + 1) % 10` = `10 % 10` = **`0`** (วนกลับจุดเริ่มต้นอัตโนมัติ)

#### การจัดการ Edge Cases และ Race Condition (100 คนกดพร้อมกัน):
1. **ใช้ตัวแปร `_count` คุมสถานะ:** แทนที่จะเดาจากตำแหน่ง `_front == _rear` (ซึ่งแยกไม่ออกว่าว่างหรือเต็ม) การมี `_count` ทำให้เช็กได้ทันทีว่า `_count == 0` คือว่าง และ `_count == _capacity` คือเต็ม
2. **ใช้ `lock (_lock)` ป้องกัน Thread ชนกัน:** ใน Web API ผู้ใช้ 100 คนจะวิ่งเข้ามาพร้อมกันบนคนละ Thread หากไม่มี `lock` 2 คนอาจอ่านค่า `_rear` ได้เลขเดียวกันแล้วเขียนข้อมูลทับกัน การใส่ `lock` บังคับให้เข้าถึง Array ได้ทีละ 1 Thread ในระดับเสี้ยวไมโครวินาที
3. **ใช้ Pattern `TryEnqueue` / `TryDequeue` (คืนค่า `bool`):** แทนที่จะโยน Exception ตอนคิวเต็มหรือคิวว่าง (ซึ่งกิน CPU มาก) เราออกแบบให้คืนค่า `false` เพื่อบอก Controller ให้ส่ง HTTP `429 Too Many Requests` หรือ `400 Bad Request` กลับไปอย่างนุ่มนวล

```csharp
// Helpers/BoundedCircularQueue.cs
namespace MatchmakingAPI.Helpers;

public class BoundedCircularQueue<T>
{
    private readonly T[] _items;
    private readonly int _capacity;
    private int _front = 0;
    private int _rear = 0;
    private int _count = 0;
    private readonly object _lock = new();

    public BoundedCircularQueue(int capacity = 10)
    {
        _capacity = capacity;
        _items = new T[capacity];
    }

    public int Count { get { lock (_lock) return _count; } }
    public int Capacity => _capacity;

    public bool TryEnqueue(T item)
    {
        lock (_lock)
        {
            if (_count == _capacity) return false; // คิวเต็ม 10/10

            _items[_rear] = item;
            _rear = (_rear + 1) % _capacity;
            _count++;
            return true;
        }
    }

    public bool TryDequeueMatch(int matchSize, out List<T> players)
    {
        lock (_lock)
        {
            players = new List<T>();
            if (_count < matchSize) return false; // คนยังไม่ครบห้อง

            for (int i = 0; i < matchSize; i++)
            {
                players.Add(_items[_front]);
                _items[_front] = default!; // คืนหน่วยความจำ (GC Friendly)
                _front = (_front + 1) % _capacity;
                _count--;
            }
            return true;
        }
    }
}
```

---

### 5.2 วิธีคิดของ Balanced Team Matchmaking (Greedy Partitioning)

#### ปัญหาที่ต้องแก้:
เมื่อดึงผู้เล่นออกจากคิวมาได้ 10 คน (5v5) หากเราแบ่ง 5 คนแรกอยู่ทีม A และ 5 คนหลังอยู่ทีม B โอกาสที่ทีมหนึ่งจะเก่งกว่าอีกทีมขาดลอยจะมีสูงมาก

#### อัลกอริทึม Greedy Balanced Partitioning:
1. **เรียงลำดับความเก่ง (Sort Descending):** เรียงผู้เล่นทั้ง 10 คนตาม `MMR` จากมากไปน้อย เพื่อให้จัดการ "ตัวแบก" (MMR สูงสุด) ก่อนเป็นอันดับแรก
2. **สุ่มลำดับกรณีแต้มเท่ากัน (Random Tie-breaking):** ใช้ `.ThenBy(_ => Guid.NewGuid())` เพื่อไม่ให้คนที่ MMR เท่ากันถูกจัดอยู่รูปแบบเดิมซ้ำๆ
3. **หย่อนใส่ทีมที่แต้มรวมน้อยกว่า (Greedy Assignment):** วนลูปทีละคน ถ้าทีม A ยังไม่ครบ 5 คน และ (ทีม B เต็มแล้ว หรือ ผลรวม MMR ทีม A $\le$ ทีม B) ให้ใส่ทีม A มิฉะนั้นใส่ทีม B

**ตัวอย่างการไล่ลอจิก (สมมติ 4 คน MMR: 2000, 1800, 1500, 1400):**
* คนที่ 1 (2000): `sumA (0) <= sumB (0)` $\rightarrow$ เข้า **Team A** (`sumA = 2000, sumB = 0`)
* คนที่ 2 (1800): `sumA (2000) > sumB (0)` $\rightarrow$ เข้า **Team B** (`sumA = 2000, sumB = 1800`)
* คนที่ 3 (1500): `sumA (2000) > sumB (1800)` $\rightarrow$ เข้า **Team B** (`sumA = 2000, sumB = 3300`)
* คนที่ 4 (1400): Team B เต็มแล้ว $\rightarrow$ เข้า **Team A** (`sumA = 3400, sumB = 3300`)
* **ผลลัพธ์:** Team A เฉลี่ย `1700` vs Team B เฉลี่ย `1650` (ต่างกันแค่ 50 แต้ม!)

---

### 5.3 วิธีคิดของระบบความปลอดภัย (PBKDF2 Hashing & JWT Authentication)

ระบบยืนยันตัวตนแบ่งออกเป็น 2 ภารกิจหลัก:

#### ภารกิจที่ 1: การเก็บรหัสผ่าน (One-Way Hashing)
* เรา **ไม่เก็บ** รหัสผ่านจริงลงฐานข้อมูล
* ตอน Register ระบบจะสุ่ม **`PasswordSalt`** (16 bytes) เฉพาะบุคคล จากนั้นนำมาผสมกับ **`PasswordKey`** (จาก `appsettings.json`) แล้วบดรวมกับรหัสผ่านด้วย **`PBKDF2`** (วนซ้ำ 100,000 รอบ) ได้ผลลัพธ์เป็น **`PasswordHash`**
* ตอน Login ระบบจะนำรหัสผ่านที่ผู้ใช้กรอก มาบดใหม่ด้วย `PasswordSalt` เดิมที่ดึงจาก SQL แล้วเทียบผลลัพธ์ทีละไบต์

#### ภารกิจที่ 2: การออกและตรวจบัตรผ่าน (JWT - JSON Web Token)
* เมื่อ Login ผ่าน `AuthHelper.CreateToken(email)` จะสร้างข้อความ JWT ที่ฝังข้อมูลตัวตน (`Claims` เช่น `email`) และวันหมดอายุ (`Expires`) จากนั้นเซ็นลายเซ็นดิจิทัลด้วย **`TokenKey`**
* เมื่อผู้ใช้ยิง API ที่มีป้าย `[Authorize]` (เช่น `MatchmakingController`) จะต้องแนบ Header `Authorization: Bearer <token>`
* **`app.UseAuthentication()`** จะใช้ `TokenKey` ตรวจลายเซ็นว่าถูกปลอมแปลงหรือหมดอายุหรือไม่ หากไม่ผ่านจะดีดกลับ `401 Unauthorized` ทันที

---

## บทที่ 6: การเชื่อมต่อทุกส่วนเข้าด้วยกันใน `Program.cs` (Dependency Injection)

การลงทะเบียน Service ใน `Program.cs` ต้องเลือก **Service Lifetime** ให้ถูกต้องตามพฤติกรรมของคลาสนั้นๆ:

```csharp
// 1. AddScoped: สร้างใหม่ 1 ครั้งต่อ 1 HTTP Request แล้วทำลายทิ้งเมื่อจบ Request
builder.Services.AddScoped<DataContextDapper>();
builder.Services.AddScoped<MatchmakingHelper>();
builder.Services.AddScoped<AuthHelper>();

// 2. AddSingleton: สร้างเพียง 1 ก้อนเดียวตลอดอายุการทำงานของเซิร์ฟเวอร์
// จำเป็นมาก! เพื่อให้ผู้เล่นทั้ง 100 คนวิ่งเข้า "คิวก้อนเดียวกัน"
builder.Services.AddSingleton(new BoundedCircularQueue<Player>(capacity: 10));
```

**ลำดับของ Middleware ใน `Program.cs` (ห้ามสลับตำแหน่ง):**
```csharp
app.UseHttpsRedirection();
app.UseAuthentication(); // 1. ตรวจบัตรผ่านก่อนว่า "คุณคือใคร"
app.UseAuthorization();  // 2. ค่อยตรวจสิทธิ์ว่า "คุณมีสิทธิ์เข้าห้องนี้ไหม"
app.MapControllers();    // 3. ส่งต่อเข้าไปทำงานใน Controller
```

---

## บทที่ 7: ลำดับการทำงานของโปรแกรม (Request Lifecycle)

โปรแกรมไม่ได้รันไฟล์เรียงตามตัวอักษร A–Z แต่ทำงานตามวงจร 3 จังหวะดังนี้:

### จังหวะที่ 1: ตอนสั่งรัน (`dotnet run`)
`01-BACKEND-MATCHMAKING.csproj` (โหลด Packages) $\rightarrow$ `launchSettings.json` (อ่านพอร์ต) $\rightarrow$ `Program.cs` (อ่าน `appsettings.json`, ลงทะเบียน DI, ตั้งค่า JWT, เปิด Middleware)

### จังหวะที่ 2: Auth Flow (`POST /Auth/Login`)
```text
[Client] ──(Email, Password)──> Program.cs ──> AuthController ([AllowAnonymous])
                                                     │
                        ┌────────────────────────────┼────────────────────────────┐
                        ▼                            ▼                            ▼
                   AuthDtos.cs             DataContextDapper.cs             AuthHelper.cs
                (รับ JSON เป็น DTO)        (ดึง Hash/Salt จาก SQL)        (บดเทียบ + สร้าง JWT)
```

### จังหวะที่ 3: Matchmaking Flow (`POST /Matchmaking/JoinQueue` & `CreateMatch`)
```text
[Client] ──(JWT Token + JSON)──> Program.cs (UseAuthentication ตรวจลายเซ็น JWT)
                                     │ (ผ่านด่าน)
                                     ▼
                          MatchmakingController ([Authorize])
                                     │
           ┌─────────────────────────┼─────────────────────────┐
           ▼                         ▼                         ▼
    PlayerJoinDto.cs       DataContextDapper.cs     BoundedCircularQueue.cs
    (รับ Name, MMR)        (INSERT/UPDATE SQL)      (TryEnqueue / TryDequeueMatch)
                                     │                         │
                                     ▼                         ▼
                                 Player.cs            MatchmakingHelper.cs
                            (Model ตรงกับ SQL)       (Greedy แบ่งทีม A/B)
                                                               │
                                                               ▼
                                                        MatchResultDto.cs
                                                    (ส่งผลลัพธ์ JSON กลับ Client)
```

---

## บทที่ 8: การคอมไพล์ รัน และทดสอบระบบ (Build, Run & Verify)

1. **ตรวจสอบความถูกต้องของโค้ด (Compile Check):**
   ```bash
   dotnet build
   ```
   *ต้องขึ้นข้อความ `Build succeeded.` และ `0 Error(s)`*

2. **สั่งรันเซิร์ฟเวอร์แบบ Auto-Reload:**
   ```bash
   dotnet watch run
   ```
   *เมื่อแก้ไขและบันทึกไฟล์ `.cs` เซิร์ฟเวอร์จะรีสตาร์ทให้อัตโนมัติ*

3. **ลำดับการทดสอบผ่าน Swagger UI (`http://localhost:<port>/swagger`):**
   * **ขั้นที่ 1:** ยิง `POST /Auth/Register` เพื่อสร้างบัญชีผู้ใช้ใหม่ (เช็กใน SSMS ว่ามีข้อมูลเข้าตาราง `Auth` และรหัสผ่านถูกเข้ารหัสเป็น `0x...`)
   * **ขั้นที่ 2:** ยิง `POST /Auth/Login` ด้วย Email/Password เดิม จะได้สตริง `token` กลับมา
   * **ขั้นที่ 3:** นำ `token` ไปใส่ใน Header `Authorization: Bearer <token>` แล้วทดลองยิง `POST /Matchmaking/JoinQueue` จำนวน 10 ครั้ง (หากยิงครั้งที่ 11 จะต้องได้ `429 Too Many Requests`)
   * **ขั้นที่ 4:** ยิง `POST /Matchmaking/CreateMatch` ระบบจะดึงผู้เล่นทั้ง 10 คนออกจากคิว แบ่งเป็น `TeamA` และ `TeamB` พร้อมแสดง `TeamAAvgMmr`, `TeamBAvgMmr` และ `MmrDiff` และอัปเดตสถานะใน SQL Server เป็น `InMatch` เสร็จสมบูรณ์
