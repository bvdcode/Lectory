import { Box, Link } from "@mui/material";
import { memo } from "react";
import Markdown from "react-markdown";
import remarkGfm from "remark-gfm";

const markdownPlugins = [remarkGfm];
const excerptElements = ["img"];

export const LibraryDescriptionExcerpt = memo(
  function LibraryDescriptionExcerpt({ text }: { text: string }) {
    return (
      <Markdown
        skipHtml
        remarkPlugins={markdownPlugins}
        allowedElements={excerptElements}
        unwrapDisallowed
        components={{ img: ({ alt }) => alt }}
      >
        {text}
      </Markdown>
    );
  },
);

export default memo(function LibraryDescription({
  text,
  hideImages = false,
}: {
  text: string;
  hideImages?: boolean;
}) {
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
          bgcolor: "action.hover",
          color: "text.primary",
          borderRadius: 0.5,
          px: 1.5,
          py: 1,
          whiteSpace: "pre-wrap",
          overflowWrap: "anywhere",
          textAlign: "start",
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
        disallowedElements={hideImages ? excerptElements : undefined}
        remarkPlugins={markdownPlugins}
        components={{
          a: ({ href, children }) => <Link href={href}>{children}</Link>,
          h1: ({ children }) => <h2>{children}</h2>,
          pre: ({ children }) => <pre dir="auto">{children}</pre>,
        }}
      >
        {text}
      </Markdown>
    </Box>
  );
});
