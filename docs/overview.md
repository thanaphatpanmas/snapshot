# Overview

> **Last updated:** 2026-12-04

สรุปสั้นๆ สำหรับคนอ่านว่า [AGENTS.md](../AGENTS.md) และ [ARCHITECTURE.md](../ARCHITECTURE.md) ของ Snapshot เขียนเรื่องอะไรไว้บ้าง

ไฟล์นี้ไม่ใช่ source of truth และไม่ได้คัดลอกกฎมา ดูรายละเอียดที่เอกสารต้นทาง และถ้าขัดกันให้ยึดเอกสารต้นทาง

## [AGENTS.md](../AGENTS.md) — วิธีทำงานของ agent

- ภาพรวมแอป (WinForms, C# 5, คอมไพล์ด้วย `csc.exe` ของ Windows) และการใช้ base ร่วมกับ Display Control
- ตารางว่าเอกสารไหนเป็นเจ้าของหัวข้อไหน รวม `DESIGN.md` และ [docs/shared-code.md](shared-code.md) ที่ต้องเหมือนกันทั้งสอง repo
- วิธีแก้เอกสาร: เลือกเอกสารเจ้าของ, ถามก่อนเพิ่มหรือเปลี่ยนกฎ, วันที่ `Last updated`, อัปเดตไฟล์นี้และผังไฟล์ไปพร้อมกัน
- สิ่งที่ต้องอ่านก่อนแก้โค้ด: ไฟล์ที่ใช้ร่วมกับ Display Control, UI ตาม `DESIGN.md`, tray menu, installer/update/ไฟล์ที่แอปเขียน และ `PRIVACY.md`
- คำสั่ง build, test, ตรวจไฟล์ร่วม และสร้าง installer รวมถึงสิ่งที่ต้องตรวจก่อนจบงาน

## [ARCHITECTURE.md](../ARCHITECTURE.md) — โครงสร้างของแอป

- [Features](../ARCHITECTURE.md#features-and-defaults): ฟีเจอร์และค่าเริ่มต้น: hotkey จับภาพ, thumbnail, markup, อัดหน้าจอ, Recent และ Check for Updates แบบติดตั้งในแอป
- [Notification area](../ARCHITECTURE.md#notification-area): คลิกซ้ายเปิดการจับภาพ ตั้งเวลา และโฟลเดอร์ภาพ (ไม่มีคำสั่งของแอป) เป็นหน้าต่างกลางหน้าจอ `TrayDialog` (ค่าเริ่มต้น) หรือเมนูตรงจุดที่คลิก (เลือกในหน้าตั้งค่า เรียกตัวเปิดเมนูของ `NotifyIcon` ผ่าน reflection) คลิกขวาเปิดเมนูแอป: Open Snapshot, Settings, Check for Updates, Exit เหมือน Script Tray เมนูทั้งสองสร้างรายการใหม่ตาม scale ของจอที่เมาส์อยู่เมื่อ scale เปลี่ยนไป (`ThemedMenu.FitToScale`)
- [Data flow](../ARCHITECTURE.md#data-flow): ลำดับตั้งแต่กด hotkey จนได้ไฟล์และ thumbnail รวมถึงการอัดหน้าจอ
- [Directory placement patterns](../ARCHITECTURE.md#directory-placement-patterns): ผังไฟล์ทั้งหมด ทิศทาง dependency และที่วางไฟล์ใหม่
- [Runtime footprint](../ARCHITECTURE.md#runtime-footprint) และ [Uninstall](../ARCHITECTURE.md#uninstall): ไฟล์ registry และ mutex ที่แอปใช้ ติดตั้งที่ `C:\Program Files` เป็นค่าเริ่มต้น และสิ่งที่ถูกลบตอนถอนการติดตั้ง
- [Decisions and limits](../ARCHITECTURE.md#decisions-and-limits): เหตุผลของการตัดสินใจหลักและข้อจำกัดที่รู้อยู่ รวมโหมด Run as administrator ที่เปิดแอปใหม่ผ่านหน้าขอสิทธิ์ เพื่อให้ลากภาพไปใส่แอปที่รันแบบผู้ดูแลระบบได้
- [Testing](../ARCHITECTURE.md#testing) และ [Build](../ARCHITECTURE.md#build): self-test ครอบคลุมอะไร อะไรต้องลองด้วยมือ และคำสั่ง build
