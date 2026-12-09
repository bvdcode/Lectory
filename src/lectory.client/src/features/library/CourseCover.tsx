import { Box, ButtonBase } from "@mui/material";
import { useTranslation } from "react-i18next";
import { PhotoProvider, PhotoView } from "react-photo-view";
import "react-photo-view/dist/react-photo-view.css";
import { concealedImageStyle } from "./courseContentWarning";

const frame = {
  width: { xs: 64, sm: 104 },
  aspectRatio: "4 / 3",
  flexShrink: 0,
  borderRadius: 1.5,
  overflow: "hidden",
} as const;

export default function CourseCover({
  url,
  concealed,
}: {
  url: string;
  concealed: boolean;
}) {
  const { t } = useTranslation();
  const image = (
    <Box
      component="img"
      alt=""
      src={url}
      sx={{
        display: "block",
        width: "100%",
        height: "100%",
        objectFit: "cover",
        ...(concealed && concealedImageStyle),
      }}
    />
  );
  if (concealed) {
    return <Box sx={frame}>{image}</Box>;
  }
  return (
    <PhotoProvider className="course-cover-gallery">
      <PhotoView src={url}>
        <ButtonBase
          aria-label={t("library.viewCover")}
          sx={{
            ...frame,
            cursor: "zoom-in",
            "&.Mui-focusVisible": {
              outline: "2px solid",
              outlineColor: "primary.main",
              outlineOffset: 2,
            },
          }}
        >
          {image}
        </ButtonBase>
      </PhotoView>
    </PhotoProvider>
  );
}
