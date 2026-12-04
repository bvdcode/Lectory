import { Box, Link } from "@mui/material";
import Markdown from "react-markdown";
import remarkGfm from "remark-gfm";

export default function LibraryDescription({ text }: { text: string }) {
  return (
    <Box
      sx={{
        color: "text.secondary",
        typography: "body1",
        overflowWrap: "anywhere",
        "& > :first-child": { mt: 0 },
        "& > :last-child": { mb: 0 },
        "& p": { whiteSpace: "pre-line" },
        "& :is(h1, h2, h3, h4, h5, h6)": {
          color: "text.primary",
          fontSize: "1.125em",
        },
        "& pre": {
          bgcolor: "background.paper",
          border: 1,
          borderColor: "divider",
          borderRadius: 1,
          overflowX: "auto",
          p: 1.5,
        },
        "& table": {
          borderCollapse: "collapse",
          display: "block",
          overflowX: "auto",
        },
        "& :is(th, td)": { border: 1, borderColor: "divider", p: 1 },
        "& img": { maxWidth: "100%", height: "auto" },
      }}
    >
      <Markdown
        skipHtml
        remarkPlugins={[remarkGfm]}
        components={{
          a: ({ href, children }) => <Link href={href}>{children}</Link>,
          h1: ({ children }) => <h2>{children}</h2>,
        }}
      >
        {text}
      </Markdown>
    </Box>
  );
}
