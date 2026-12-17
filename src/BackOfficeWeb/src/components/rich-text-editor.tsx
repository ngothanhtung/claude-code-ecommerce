import { EditorContent, useEditor, useEditorState, type Editor } from "@tiptap/react"
import StarterKit from "@tiptap/starter-kit"
import Image from "@tiptap/extension-image"
import TextAlign from "@tiptap/extension-text-align"
import { TableKit } from "@tiptap/extension-table"
import {
  AlignCenterIcon,
  AlignLeftIcon,
  AlignRightIcon,
  BoldIcon,
  CodeXmlIcon,
  Heading2Icon,
  Heading3Icon,
  ImageIcon,
  ItalicIcon,
  LinkIcon,
  ListIcon,
  ListOrderedIcon,
  MinusIcon,
  PilcrowIcon,
  QuoteIcon,
  Redo2Icon,
  StrikethroughIcon,
  TableIcon,
  UnderlineIcon,
  Undo2Icon,
  UnlinkIcon,
} from "lucide-react"
import { useEffect, useRef, useState, type ReactNode, type MouseEvent } from "react"
import { toast } from "sonner"
import { MediaLibraryDialog } from "@/components/media-library"
import type { MediaItem, MediaSource } from "@/lib/media"
import { cn } from "@/lib/utils"
import { Button } from "@/components/ui/button"
import { InputGroupTextarea } from "@/components/ui/input-group"
import { Separator } from "@/components/ui/separator"
import { Toggle } from "@/components/ui/toggle"
import { t } from "@/lib/i18n"

/**
 * WYSIWYG editor for product descriptions, CMS pages, news and HTML widgets.
 *
 * Built on Tiptap (ProseMirror). Content is parsed into a fixed schema, so markup the schema does
 * not know (scripts, inline event handlers, iframes, style attributes) is dropped on load and on
 * every edit, including text pasted in from other sites or typed into the HTML view. Links only
 * accept http(s), mailto and tel. The server sanitises HTML again on save.
 *
 * Images come from the image library (`MediaLibraryDialog`: pick or upload, saved under `mediaSource`). Dragging a
 * corner resizes an image (ratio kept); only `width` is stored, so images still shrink on narrow screens.
 */

const SAFE_PROTOCOLS = ["http", "https", "mailto", "tel"]

export function isSafeUrl(url: string) {
  const value = url.trim()
  if (value.startsWith("/") || value.startsWith("#")) return !value.startsWith("//")
  try {
    const parsed = new URL(value)
    return SAFE_PROTOCOLS.includes(parsed.protocol.replace(":", ""))
  } catch {
    return false
  }
}

/**
 * Content image: drag one of the 4 corners to resize (ratio kept). Only `width` is written to the HTML, never `height`,
 * so the image keeps shrinking to fit narrow screens without being distorted. The file itself is not changed.
 */
const ContentImage = Image.extend({
  addAttributes() {
    return { ...this.parent?.(), height: { default: null, parseHTML: () => null, renderHTML: () => ({}) } }
  },
  // Tiptap's node view only sizes the image when it is created; when `width` changes from outside (undo, other
  // content loaded at the same position) re-apply the size after every update.
  addNodeView() {
    const create = this.parent?.()
    if (!create) return null
    return (props) => {
      const view = create(props)
      const update = view.update?.bind(view)
      if (!update) return view
      view.update = (node, ...rest) => {
        const ok = update(node, ...rest)
        const img = (view.dom as HTMLElement).querySelector("img")
        if (ok && img) {
          img.style.width = node.attrs.width ? `${node.attrs.width}px` : ""
          img.style.height = node.attrs.width && node.attrs.height ? `${node.attrs.height}px` : ""
        }
        return ok
      }
      return view
    }
  },
}).configure({
  allowBase64: false,
  resize: { enabled: true, directions: ["top-left", "top-right", "bottom-left", "bottom-right"], minWidth: 60, minHeight: 40, alwaysPreserveAspectRatio: true },
})

/**
 * Formatting buttons are shadcn Toggles (pressed = active mark/block); one-shot actions
 * (undo, insert image…) are ghost icon Buttons. mousedown is cancelled so the editor keeps its selection.
 */
function ToolButton({
  label,
  active,
  disabled,
  onClick,
  children,
}: {
  label: string
  active?: boolean
  disabled?: boolean
  onClick: () => void
  children: ReactNode
}) {
  const keepSelection = (e: MouseEvent<HTMLElement>) => e.preventDefault()
  if (active === undefined) {
    return (
      <Button type="button" variant="ghost" size="icon-sm" title={label} aria-label={label} disabled={disabled} onMouseDown={keepSelection} onClick={onClick}>
        {children}
      </Button>
    )
  }
  return (
    <Toggle size="sm" title={label} aria-label={label} pressed={active} disabled={disabled} onMouseDown={keepSelection} onPressedChange={() => onClick()}>
      {children}
    </Toggle>
  )
}

function Divider() {
  return <Separator orientation="vertical" className="mx-1 h-5" />
}

function Toolbar({ editor, sourceMode, onToggleSource, mediaSource }: { editor: Editor; sourceMode: boolean; onToggleSource: () => void; mediaSource: MediaSource }) {
  const [libraryOpen, setLibraryOpen] = useState(false)
  const state = useEditorState({
    editor,
    selector: ({ editor: e }) => ({
      bold: e.isActive("bold"),
      italic: e.isActive("italic"),
      underline: e.isActive("underline"),
      strike: e.isActive("strike"),
      h2: e.isActive("heading", { level: 2 }),
      h3: e.isActive("heading", { level: 3 }),
      paragraph: e.isActive("paragraph"),
      bullet: e.isActive("bulletList"),
      ordered: e.isActive("orderedList"),
      quote: e.isActive("blockquote"),
      link: e.isActive("link"),
      left: e.isActive({ textAlign: "left" }),
      center: e.isActive({ textAlign: "center" }),
      right: e.isActive({ textAlign: "right" }),
      table: e.isActive("table"),
      canUndo: e.can().undo(),
      canRedo: e.can().redo(),
    }),
  })

  const chain = () => editor.chain().focus()
  const off = sourceMode

  const setLink = () => {
    const previous = editor.getAttributes("link").href as string | undefined
    const url = window.prompt(t("Địa chỉ liên kết (https://…, /duong-dan, mailto:…)"), previous ?? "https://")
    if (url === null) return
    if (url.trim() === "") {
      chain().extendMarkRange("link").unsetLink().run()
      return
    }
    if (!isSafeUrl(url)) {
      toast.error(t("Liên kết không hợp lệ. Chỉ dùng http(s), mailto, tel hoặc đường dẫn trong cửa hàng."))
      return
    }
    chain().extendMarkRange("link").setLink({ href: url.trim() }).run()
  }

  // Inserts the picked images where the caret was before the picker opened.
  const insertFromLibrary = (items: MediaItem[]) => {
    setLibraryOpen(false)
    if (items.length === 0) return
    chain()
      .insertContent(items.map((item) => ({ type: "image", attrs: { src: item.url, alt: item.alt || item.title } })))
      .run()
  }

  return (
    <div className="flex flex-wrap items-center gap-0.5 border-b bg-muted/30 px-1.5 py-1" role="toolbar" aria-label={t("Định dạng văn bản")}>
      <ToolButton label={t("Hoàn tác")} disabled={off || !state.canUndo} onClick={() => chain().undo().run()}>
        <Undo2Icon />
      </ToolButton>
      <ToolButton label={t("Làm lại")} disabled={off || !state.canRedo} onClick={() => chain().redo().run()}>
        <Redo2Icon />
      </ToolButton>
      <Divider />
      <ToolButton label={t("Đoạn văn")} active={state.paragraph} disabled={off} onClick={() => chain().setParagraph().run()}>
        <PilcrowIcon />
      </ToolButton>
      <ToolButton label={t("Tiêu đề lớn")} active={state.h2} disabled={off} onClick={() => chain().toggleHeading({ level: 2 }).run()}>
        <Heading2Icon />
      </ToolButton>
      <ToolButton label={t("Tiêu đề nhỏ")} active={state.h3} disabled={off} onClick={() => chain().toggleHeading({ level: 3 }).run()}>
        <Heading3Icon />
      </ToolButton>
      <Divider />
      <ToolButton label={t("In đậm")} active={state.bold} disabled={off} onClick={() => chain().toggleBold().run()}>
        <BoldIcon />
      </ToolButton>
      <ToolButton label={t("In nghiêng")} active={state.italic} disabled={off} onClick={() => chain().toggleItalic().run()}>
        <ItalicIcon />
      </ToolButton>
      <ToolButton label={t("Gạch chân")} active={state.underline} disabled={off} onClick={() => chain().toggleUnderline().run()}>
        <UnderlineIcon />
      </ToolButton>
      <ToolButton label={t("Gạch ngang")} active={state.strike} disabled={off} onClick={() => chain().toggleStrike().run()}>
        <StrikethroughIcon />
      </ToolButton>
      <Divider />
      <ToolButton label={t("Danh sách chấm")} active={state.bullet} disabled={off} onClick={() => chain().toggleBulletList().run()}>
        <ListIcon />
      </ToolButton>
      <ToolButton label={t("Danh sách số")} active={state.ordered} disabled={off} onClick={() => chain().toggleOrderedList().run()}>
        <ListOrderedIcon />
      </ToolButton>
      <ToolButton label={t("Trích dẫn")} active={state.quote} disabled={off} onClick={() => chain().toggleBlockquote().run()}>
        <QuoteIcon />
      </ToolButton>
      <ToolButton label={t("Đường kẻ ngang")} disabled={off} onClick={() => chain().setHorizontalRule().run()}>
        <MinusIcon />
      </ToolButton>
      <Divider />
      <ToolButton label={t("Căn trái")} active={state.left} disabled={off} onClick={() => chain().setTextAlign("left").run()}>
        <AlignLeftIcon />
      </ToolButton>
      <ToolButton label={t("Căn giữa")} active={state.center} disabled={off} onClick={() => chain().setTextAlign("center").run()}>
        <AlignCenterIcon />
      </ToolButton>
      <ToolButton label={t("Căn phải")} active={state.right} disabled={off} onClick={() => chain().setTextAlign("right").run()}>
        <AlignRightIcon />
      </ToolButton>
      <Divider />
      <ToolButton label={t("Chèn liên kết")} active={state.link} disabled={off} onClick={setLink}>
        <LinkIcon />
      </ToolButton>
      <ToolButton label={t("Bỏ liên kết")} disabled={off || !state.link} onClick={() => chain().unsetLink().run()}>
        <UnlinkIcon />
      </ToolButton>
      <ToolButton label={t("Chèn ảnh từ thư viện")} disabled={off} onClick={() => setLibraryOpen(true)}>
        <ImageIcon />
      </ToolButton>
      <MediaLibraryDialog open={libraryOpen} onOpenChange={setLibraryOpen} uploadSource={mediaSource} multiple onSelect={insertFromLibrary} />
      <ToolButton
        label={state.table ? t("Xoá bảng") : t("Chèn bảng")}
        active={state.table}
        disabled={off}
        onClick={() => (state.table ? chain().deleteTable().run() : chain().insertTable({ rows: 3, cols: 2, withHeaderRow: false }).run())}
      >
        <TableIcon />
      </ToolButton>
      <span className="ml-auto" />
      <ToolButton label={sourceMode ? t("Quay lại soạn thảo") : t("Sửa HTML")} active={sourceMode} onClick={onToggleSource}>
        <CodeXmlIcon />
      </ToolButton>
    </div>
  )
}

export function RichTextEditor({
  id,
  value,
  onChange,
  placeholder,
  minHeight = "12rem",
  mediaSource = "editor",
  "aria-invalid": invalid,
}: {
  id?: string
  value: string
  onChange: (html: string) => void
  placeholder?: string
  minHeight?: string
  /** Image library source new uploads from this editor are saved under (the picker still shows every image). */
  mediaSource?: MediaSource
  "aria-invalid"?: boolean
}) {
  const [sourceMode, setSourceMode] = useState(false)
  const [source, setSource] = useState("")
  const lastEmitted = useRef(value)

  const editor = useEditor({
    extensions: [
      StarterKit.configure({
        heading: { levels: [2, 3, 4] },
        link: {
          openOnClick: false,
          autolink: true,
          protocols: ["mailto", "tel"],
          isAllowedUri: (url) => isSafeUrl(url),
          HTMLAttributes: { rel: "noopener noreferrer nofollow", target: null },
        },
      }),
      ContentImage,
      TextAlign.configure({ types: ["heading", "paragraph"] }),
      TableKit.configure({ table: { resizable: false } }),
    ],
    content: value || "",
    immediatelyRender: true,
    editorProps: {
      attributes: {
        ...(id ? { id } : {}),
        class: "rte-content max-w-none px-4 py-3 outline-none",
        style: `min-height:${minHeight}`,
        "aria-multiline": "true",
        role: "textbox",
        ...(placeholder ? { "data-placeholder": placeholder } : {}),
      },
    },
    onUpdate: ({ editor: e }) => {
      // Tiptap keeps an empty paragraph at the end so the caret can leave a list/table; don't store it.
      const html = e.isEmpty ? "" : e.getHTML().replace(/(<p><\/p>)+$/, "")
      lastEmitted.current = html
      onChange(html)
    },
  })

  // Accept new content from outside (form reset, data loaded after mount) without fighting typing.
  useEffect(() => {
    if (!editor || value === lastEmitted.current) return
    lastEmitted.current = value
    editor.commands.setContent(value || "", { emitUpdate: false })
  }, [editor, value])

  const toggleSource = () => {
    if (!editor) return
    if (!sourceMode) {
      setSource(editor.isEmpty ? "" : editor.getHTML())
      setSourceMode(true)
    } else {
      // Re-parse through the schema: anything unsafe or unsupported is removed here.
      editor.commands.setContent(source, { emitUpdate: true })
      setSourceMode(false)
    }
  }

  if (!editor) return null

  return (
    <div
      className={cn(
        "overflow-hidden rounded-lg border bg-background focus-within:border-ring focus-within:ring-3 focus-within:ring-ring/50",
        invalid && "border-destructive"
      )}
    >
      <Toolbar editor={editor} sourceMode={sourceMode} onToggleSource={toggleSource} mediaSource={mediaSource} />
      {sourceMode ? (
        <InputGroupTextarea
          aria-label={t("Mã HTML")}
          className="resize-y px-4 py-3 font-mono text-xs"
          style={{ minHeight }}
          value={source}
          spellCheck={false}
          onChange={(e) => setSource(e.target.value)}
        />
      ) : (
        <EditorContent editor={editor} />
      )}
      {sourceMode ? (
        <p className="border-t bg-muted/30 px-4 py-2 text-xs text-muted-foreground">
          {t("Thẻ không được hỗ trợ (script, iframe, style…) sẽ bị loại bỏ khi quay lại chế độ soạn thảo.")}
        </p>
      ) : null}
    </div>
  )
}
