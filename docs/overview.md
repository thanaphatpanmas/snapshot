# Overview

> **Last updated:** 2026-12-07

สรุปสั้นๆ สำหรับคนอ่านว่า [AGENTS.md](../AGENTS.md) และ [ARCHITECTURE.md](../ARCHITECTURE.md) ของ Snapshot เขียนเรื่องอะไรไว้บ้าง

ไฟล์นี้ไม่ใช่ source of truth และไม่ได้คัดลอกกฎมา ดูรายละเอียดที่เอกสารต้นทาง และถ้าขัดกันให้ยึดเอกสารต้นทาง

## [AGENTS.md](../AGENTS.md) — วิธีทำงานของ agent

- แอป WinForms ใช้ C# 5 คอมไพล์ด้วย `csc.exe` ของ Windows และใช้โค้ดพื้นฐานบางส่วนร่วมกับ Script Tray และ Display Control
- [ไฟล์ที่ใช้ร่วมกัน](shared-code.md) ระบุว่าไฟล์ไหนต้องตรงกันและตรวจจาก repo ไหนได้บ้าง
- วิธีแก้เอกสาร: เลือกเอกสารเจ้าของ, ถามก่อนเพิ่มหรือเปลี่ยนกฎ, วันที่ `Last updated`, อัปเดตไฟล์นี้และผังไฟล์ไปพร้อมกัน
- สิ่งที่ต้องอ่านก่อนแก้โค้ด: ไฟล์ที่ใช้ร่วมกับ Display Control, UI ตาม `DESIGN.md`, tray menu, installer/update/ไฟล์ที่แอปเขียน และ `PRIVACY.md`
- คำสั่ง build, test, ตรวจไฟล์ร่วม และสร้าง installer รวมถึงสิ่งที่ต้องตรวจก่อนจบงาน
- เมื่อแก้เรื่องความเร็วหรือ RAM ให้วัดงานเดิมก่อนและหลัง และแยกผลตอนว่างจากตอนใช้งาน

## [ARCHITECTURE.md](../ARCHITECTURE.md) — โครงสร้างของแอป

- [Features](../ARCHITECTURE.md#features-and-defaults): คีย์ลัดจับภาพ การตั้งเวลาปิดภาพตัวอย่างหรือค้างไว้จนกว่าจะปิด การคัดลอกรูปเข้าคลิปบอร์ด Markup อัดหน้าจอ Recent และการอัปเดตในแอป
- [Notification area](../ARCHITECTURE.md#notification-area): คลิกซ้ายเปิดการจับภาพ ตั้งเวลา และโฟลเดอร์ภาพ (ไม่มีคำสั่งของแอป) เป็นหน้าต่างกลางหน้าจอ `TrayDialog` (ค่าเริ่มต้น) หรือเมนูตรงจุดที่คลิก (เลือกในหน้าตั้งค่า เรียกตัวเปิดเมนูของ `NotifyIcon` ผ่าน reflection) คลิกขวาเปิดเมนูแอป: Open Snapshot, Settings, Check for Updates, Exit เหมือน Script Tray เมนูทั้งสองสร้างรายการใหม่ตาม scale ของจอที่เมาส์อยู่เมื่อ scale เปลี่ยนไป (`ThemedMenu.FitToScale`)
- [Data flow](../ARCHITECTURE.md#data-flow): ลำดับตั้งแต่กด hotkey จนได้ไฟล์และภาพตัวอย่างที่ลากไปวางได้ รวมถึงการอัดหน้าจอ
- [Directory placement patterns](../ARCHITECTURE.md#directory-placement-patterns): ผังไฟล์ทั้งหมด ทิศทาง dependency และที่วางไฟล์ใหม่ ([README preview](preview.png), [quick interaction](quick-use.png))
- [Runtime footprint](../ARCHITECTURE.md#runtime-footprint) และ [Uninstall](../ARCHITECTURE.md#uninstall): ไฟล์ registry และ mutex ที่แอปใช้ ติดตั้งที่ `C:\Program Files` เป็นค่าเริ่มต้น และสิ่งที่ถูกลบตอนถอนการติดตั้ง การเซฟค่าตั้งต้นเขียนไฟล์ชั่วคราวก่อนแทนที่ไฟล์เดิม
- [Decisions and limits](../ARCHITECTURE.md#decisions-and-limits): เหตุผลของการตัดสินใจหลักและข้อจำกัดที่รู้อยู่ รวมโหมด Run as administrator ที่เปิดแอปใหม่ผ่านหน้าขอสิทธิ์ เพื่อให้ลากภาพไปใส่แอปที่รันแบบผู้ดูแลระบบได้
- [Performance](../ARCHITECTURE.md#performance) การอัดหน้าจอใช้บัฟเฟอร์เดิมซ้ำตามขนาดพื้นที่ที่อัด ควรวัดเวลาเปิดตัวเลือกพื้นที่แยกจาก CPU, RAM และเฟรมเรตขณะอัด
- [Testing](../ARCHITECTURE.md#testing) และ [Build](../ARCHITECTURE.md#build): self-test ครอบคลุมอะไร อะไรต้องลองด้วยมือ และคำสั่ง build
