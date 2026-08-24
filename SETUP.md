# SETUP

---

## กฎเหล็ก 2 ข้อ

1. **`git pull` ก่อนเปิด Unity เสมอ** — ถ้าเปิด Unity ค้างไว้แล้ว pull, Unity จะเขียนไฟล์เก่าทับกลับ
2. **ปิด Unity ก่อน commit** — ให้ Unity เขียนไฟล์ลงดิสก์ครบก่อน

---

## Part 1 — ติดตั้ง

### 1.1 Unity `6000.3.22f1`

Module ที่ต้องติ๊กตอนลง:
- Microsoft Visual Studio **หรือ** Visual Studio Code (เลือกอย่างใดอย่างหนึ่ง)
- Build Support ตามเครื่องตัวเอง (Windows / Mac / Linux)

### 1.2 Git LFS

```bash
git lfs install
```

---

## Part 2 — ดึงโปรเจกต์

```bash
cd path/ที่อยากเก็บโปรเจกต์
git clone https://github.com/dewnoi/Hydrosphere.git
cd Hydrosphere
git checkout dev
git lfs pull
```

เปิดใน Unity Hub → **Open** → เลือกโฟลเดอร์ `Hydrosphere`

---

## Part 3 — ตั้งค่า (ครั้งเดียวต่อเครื่อง)

### 3.1 ตรวจ Editor Settings

Edit → Project Settings → Editor

- Version Control Mode = **Visible Meta Files**
- Asset Serialization Mode = **Force Text**

ควรเป็นแบบนี้อยู่แล้ว ถ้าไม่ใช่ แจ้งทีม อย่าแก้เอง

### 3.2 ตั้ง Smart Merge

**Windows** 

```bash
git config --global merge.tool unityyamlmerge
```
```bash
git config --global mergetool.unityyamlmerge.cmd '"C:/Program Files/Unity/Hub/Editor/6000.3.22f1/Editor/Data/Tools/UnityYAMLMerge.exe" merge -p "$BASE" "$REMOTE" "$LOCAL" "$MERGED"'
```
```bash
git config --global mergetool.unityyamlmerge.trustExitCode false
```

**Linux**

```bash
git config --global merge.tool unityyamlmerge
```
```bash
git config --global mergetool.unityyamlmerge.cmd '"$HOME/Unity/Hub/Editor/6000.3.22f1/Editor/Data/Tools/UnityYAMLMerge" merge -p "$BASE" "$REMOTE" "$LOCAL" "$MERGED"'
```
```bash
git config --global mergetool.unityyamlmerge.trustExitCode false
```

### 3.3 ตรวจว่าตั้งถูก

```bash
git config --global --get-regexp mergetool
```

ควรเห็น path เต็ม ๆ และ `$BASE $REMOTE $LOCAL $MERGED` 

เช็คว่าไฟล์มีอยู่จริง:

```bash
# Windows
ls "/c/Program Files/Unity/Hub/Editor/6000.3.22f1/Editor/Data/Tools/UnityYAMLMerge.exe"

# Linux
ls "$HOME/Unity/Hub/Editor/6000.3.22f1/Editor/Data/Tools/UnityYAMLMerge"
```

### 3.4 ตรวจว่าใช้ได้จริง

ปิด Unity แล้วรัน:

```bash
git status
```

ควรได้ `nothing to commit, working tree clean`

---

## Part 4 — Workflow

### เริ่มงาน (ยังไม่เปิด Unity)

```bash
git checkout dev
git pull
git checkout -b feature/ชื่องานที่ทำ
```

### ระหว่างทำงาน

เปิด Unity ทำงานตามปกติ — commit บ่อย ๆ อย่าดองงานไว้เป็นวัน

### จบงาน (ปิด Unity ก่อน)

```bash
git add .
git commit -m "อธิบายสั้น ๆ ว่าทำอะไร"
git pull
git push -u origin feature/ชื่องานที่ทำ
```

### เปิด Pull Request

1. เข้า GitHub → กดปุ่ม **Compare & pull request**
2. base = `dev` 
3. เขียนสั้น ๆ ว่าทำอะไร
4. ให้เพื่อนรีวิว → merge

### หลัง PR ถูก merge

```bash
git checkout dev
git pull
git branch -d feature/ชื่องานที่ทำ
```

---

## Part 5 — เวลา scene ชนกัน

ถ้า `git pull` แล้วขึ้น `CONFLICT` ที่ไฟล์ `.unity` หรือ `.prefab`

```bash
git mergetool
# เปิด Unity ตรวจว่า scene ยังปกติ
git add .
git commit
```

**อย่าแก้ไฟล์ `.unity` ด้วยมือ** พังแน่นอน

---

## ห้ามทำ

- push ตรงเข้า `main`
- commit โฟลเดอร์ `Library/`
- `git push --force`