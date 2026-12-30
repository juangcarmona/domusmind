import { Children, Fragment } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import Markdown from "react-markdown";
import remarkGfm from "remark-gfm";
import "./chat-answer.css";

const rememberedPath = "/chats?remembered=1";
const homeReviewPath = /^\/homes\/[0-9a-f-]{36}\/manage\?connection=[0-9a-f-]{36}&entity=[a-z0-9_.]+&room=[^\s&#]*&kind=[a-z0-9_]+$/i;

export function ChatAnswer({ text }: { text: string }) {
  const { t } = useTranslation("agents");

  return <section className="chat-answer">
    <Markdown remarkPlugins={[remarkGfm]} skipHtml disallowedElements={["img"]}
      components={{
        p: ({ children }) => <p>{Children.map(children, child =>
          typeof child !== "string" ? child : child.split("\n").map((line, index) => <Fragment key={index}>
            {index > 0 && "\n"}
            {line.trim() === rememberedPath ? <Link to={rememberedPath}>{t("homeReferences.undo")}</Link>
              : homeReviewPath.test(line.trim()) ? <Link to={line.trim()}>{t("reviewHomeSetup")}</Link> : line}
          </Fragment>))}</p>,
        a: ({ href, children }) => href === rememberedPath
          ? <Link to={href}>{t("homeReferences.undo")}</Link>
          : href && homeReviewPath.test(href)
          ? <Link to={href}>{t("reviewHomeSetup")}</Link>
          : href ? <a href={href}>{children}</a> : <>{children}</>,
        table: ({ children }) => <div className="chat-answer-table"><table>{children}</table></div>,
      }}>
      {text}
    </Markdown>
  </section>;
}
