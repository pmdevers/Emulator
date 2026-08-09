namespace Emulator;

public static class Programs
{
    // ── Welcome + input prompt program ──────────────────────────────────────
    //
    // 1000:0100  MOV AH, 09h
    // 1000:0102  MOV DX, 0123h          ; point at welcome string
    // 1000:0105  INT 21h                ; print it
    // 1000:0107  MOV AH, 09h
    // 1000:0109  MOV DX, 013Dh          ; point at prompt string
    // 1000:010C  INT 21h                ; print it
    // 1000:010E  MOV AH, 01h            ; read char with echo
    // 1000:0110  INT 21h
    // 1000:0112  CMP AL, 0Dh            ; Enter pressed?
    // 1000:0114  JE  011Ah              ; yes -> newline + exit
    // 1000:0116  JMP 010Eh              ; no  -> keep reading
    // 1000:0118  MOV AH, 02h
    // 1000:011A  MOV DL, 0Ah            ; LF
    // 1000:011C  INT 21h
    // 1000:011E  MOV AX, 4C00h
    // 1000:0121  INT 21h
    //
    // Data at 0123:
    //   "Welcome to 8088 Emulator!\r\n$"   (29 bytes, ends at 013C)
    //   "Enter command: $"                 (16 bytes, starts at 013D)
    public static byte[] WelcomeProgram = new byte[]
    {
        // --- CODE ---
        0xB4, 0x09,             // 0100: MOV AH, 09h
        0xBA, 0x23, 0x01,       // 0102: MOV DX, 0123h
        0xCD, 0x21,             // 0105: INT 21h

        0xB4, 0x09,             // 0107: MOV AH, 09h
        0xBA, 0x3D, 0x01,       // 0109: MOV DX, 013Dh
        0xCD, 0x21,             // 010C: INT 21h

        // input_loop:
        0xB4, 0x01,             // 010E: MOV AH, 01h
        0xCD, 0x21,             // 0110: INT 21h
        0x3C, 0x0D,             // 0112: CMP AL, 0Dh
        0x74, 0x04,             // 0114: JE  011Ah
        0xEB, 0xF6,             // 0116: JMP 010Eh

        // done:
        0xB4, 0x02,             // 0118: MOV AH, 02h
        0xB2, 0x0A,             // 011A: MOV DL, 0Ah
        0xCD, 0x21,             // 011C: INT 21h
        0xB8, 0x00, 0x4C,       // 011E: MOV AX, 4C00h
        0xCD, 0x21,             // 0121: INT 21h

        // --- DATA at 0123 ---
        // "Welcome to 8088 Emulator!\r\n$"
        0x57, 0x65, 0x6C, 0x63, 0x6F, 0x6D, 0x65, 0x20, // Welcome 
        0x74, 0x6F, 0x20, 0x38, 0x30, 0x38, 0x38, 0x20, // to 8088 
        0x45, 0x6D, 0x75, 0x6C, 0x61, 0x74, 0x6F, 0x72, // Emulator
        0x21, 0x0D, 0x0A, 0x24,                         // !\r\n$

        // "Enter command: $"  (starts at 013D)
        0x45, 0x6E, 0x74, 0x65, 0x72, 0x20,             // Enter 
        0x63, 0x6F, 0x6D, 0x6D, 0x61, 0x6E, 0x64, 0x3A, // command:
        0x20, 0x24                                       // ' '$
    };
    // MOV AX, 0x1234  (B8 34 12)
    // ADD AX, 0x0001  (05 01 00)
    // MOV BX, AX      (89 C3)
    // HLT             (F4)
    public static byte[] Tiny_Assembly_Test_Program = new byte[] {
    0xB8, 0x34, 0x12,
    0x05, 0x01, 0x00,
    0x89, 0xC3,
    0xF4
};


    // Program array byte layout:
    // Offsets 0x0100 to 0x0111 (18 bytes of code)
    // Offset 0x0112 starts "Hello, World!$"
    public static byte[] Hello_World = new byte[]
    {
        // --- CODE (18 bytes total) ---
        0xB4, 0x09,             // 0x0100: MOV AH, 09h
        0xBA, 0x12, 0x01,       // 0x0102: MOV DX, 0112h  <-- Pointing to 0x0100 + 18 (0x0112)
        0xCD, 0x21,             // 0x0105: INT 21h
        0xB4, 0x02,             // 0x0107: MOV AH, 02h
        0xB2, 0x0A,             // 0x0109: MOV DL, 0Ah    ('\n')
        0xCD, 0x21,             // 0x010B: INT 21h
        0xB8, 0x00, 0x4C,       // 0x010D: MOV AX, 4C00h
        0xCD, 0x21,             // 0x0110: INT 21h

        // --- DATA (starts at array index 18 / memory offset 0x0112) ---
        0x48, 0x65, 0x6C, 0x6C, 0x6F, 0x2C, 0x20, // "Hello, "
        0x57, 0x6F, 0x72, 0x6C, 0x64, 0x21, 0x24  // "World!$"
    };

    // Real-Mode x86 Test Loop:
    // poll_status:
    //   IN AL, 64h         ; E4 64  (Read 8042 Status)
    //   TEST AL, 01h       ; A8 01  (Check Output Buffer Full bit)
    //   JZ poll_status     ; 74 FA  (Loop while buffer is empty)
    // read_key:
    //   IN AL, 60h         ; E4 60  (Read Scan Code)
    //   CMP AL, 10h        ; 3C 10  (Is scan code 10h = 'q' make code?)
    //   JNE poll_status    ; 75 F4  (If not 'q', continue polling)
    // exit:
    //   MOV AX, 4C00h      ; B8 00 4C
    //   INT 21h            ; CD 21

    public static byte[] InputProgram = new byte[]
    {
        0xE4, 0x64,
        0xA8, 0x01,
        0x74, 0xFA,
        0xE4, 0x60,
        0x3C, 0x10,
        0x75, 0xF4,
        0xB8, 0x00, 0x4C,
        0xCD, 0x21
    };

    // ── FillScreen ───────────────────────────────────────────────────────────
    //
    // Sets Mode 13h (320×200, 256-colour) via INT 10h then fills every pixel
    // with a colour index derived from (x XOR y) so you get a colourful pattern.
    //
    // 1000:0100  MOV AX, 0013h    ; set video mode 13h
    // 1000:0103  INT 10h
    //
    // ; outer loop: DX = row (0..199)
    // 1000:0105  XOR DX, DX
    // row_loop:
    // 1000:0107  XOR CX, CX      ; CX = col (0..319)
    // col_loop:
    // 1000:0109  MOV AL, CL
    // 1000:010B  XOR AL, DL      ; colour = x XOR y
    // 1000:010D  MOV AH, 0Ch     ; write pixel
    // 1000:010F  XOR BH, BH      ; page 0
    // 1000:0111  INT 10h
    // 1000:0113  INC CX
    // 1000:0115  CMP CX, 320     ; 320 = 0x140
    // 1000:0119  JL  col_loop    ; (short) -> 010Ah
    // 1000:011B  INC DX
    // 1000:011C  CMP DX, 200     ; 200 = 0xC8
    // 1000:0120  JL  row_loop    ; -> 0107h
    //
    // ; spin forever (keep display alive)
    // 1000:0122  JMP 0122h
    public static byte[] FillScreen = new byte[]
    {
        // 0100: MOV AX, 0013h
        0xB8, 0x13, 0x00,
        // 0103: INT 10h
        0xCD, 0x10,

        // 0105: XOR DX, DX
        0x31, 0xD2,

        // row_loop (0107):
        // 0107: XOR CX, CX
        0x31, 0xC9,

        // col_loop (0109):
        // 0109: MOV AL, CL
        0x8A, 0xC1,
        // 010B: XOR AL, DL
        0x32, 0xC2,
        // 010D: MOV AH, 0Ch
        0xB4, 0x0C,
        // 010F: XOR BH, BH
        0x30, 0xFF,
        // 0111: INT 10h
        0xCD, 0x10,
        // 0113: INC CX
        0x41,
        // 0114: CMP CX, 0140h (320)
        0x81, 0xF9, 0x40, 0x01,
        // 0118: JL col_loop (rel = 0109 - 011A = -17 = 0xEF)
        0x7C, 0xEF,

        // 011A: INC DX
        0x42,
        // 011B: CMP DX, 0C8h (200)
        0x81, 0xFA, 0xC8, 0x00,
        // 011F: JL row_loop (rel = 0107 - 0121 = -26 = 0xE6)
        0x7C, 0xE6,

        // 0121: JMP 0121h (spin)
        0xEB, 0xFE,
    };

    public static byte[] echoHardwareProgram = new byte[]
    {
        0xE4, 0x64,       // 1000:0100  IN   AL, 64h
        0xA8, 0x01,       // 1000:0102  TEST AL, 01h
        0x74, 0xFA,       // 1000:0104  JZ   1000:0100
        0xE4, 0x60,       // 1000:0106  IN   AL, 60h
        0x3C, 0x10,       // 1000:0108  CMP  AL, 10h      (Is 'q'?)
        0x74, 0x0C,       // 1000:010A  JE   1000:0118    (Jump to exit)
        0xA8, 0x80,       // 1000:010C  TEST AL, 80h      (Is Break Code?)
        0x75, 0xF0,       // 1000:010E  JNZ  1000:0100    (Ignore key releases)
        0xB4, 0x02,       // 1000:0110  MOV  AH, 02h      (DOS Print Char)
        0xB2, 0x2A,       // 1000:0112  MOV  DL, '*'      (Ascii '*')
        0xCD, 0x21,       // 1000:0114  INT  21h
        0xEB, 0xE8,       // 1000:0116  JMP  1000:0100    (Loop back)
        0xB8, 0x00, 0x4C, // 1000:0118  MOV  AX, 4C00h
        0xCD, 0x21        // 1000:011B  INT  21h          (Exit)
    };
}
