-- Applied through MCP as 20261207143747; local version reconciled to hosted history.
-- Preserve existing broad categories and task references.
INSERT INTO ref.category (mode,slug,name,sort_order) VALUES
('forge','software-development-group','Software & Development',100),
('forge','design-multimedia','Design & Multimedia',101),
('forge','writing-language-documents','Writing, Language & Documents',102),
('forge','data-analytics','Data & Analytics',103),
('forge','marketing-online-business','Marketing & Online Business',104),
('forge','administrative-educational','Administrative & Educational Tasks',105)
ON CONFLICT (mode,slug) DO NOTHING;

INSERT INTO ref.category (mode,slug,name,parent_id,sort_order)
SELECT 'forge', v.slug,v.name,p.id,v.position FROM (VALUES
('web-development','Web Development','software-development-group',1),
('mobile-app-development','Mobile App Development','software-development-group',2),
('software-development','Software Development','software-development-group',3),
('programming-coding','Programming & Coding','software-development-group',4),
('bug-fixing','Bug Fixing & Debugging','software-development-group',5),
('ui-ux-design','UI/UX Design','software-development-group',6),
('database-management','Database Management','software-development-group',7),
('api-integration','API Integration','software-development-group',8),
('website-testing','Website Testing & Quality Assurance','software-development-group',9),
('technical-support','Technical Support & Troubleshooting','software-development-group',10),
('networking','Computer Networking Tasks','software-development-group',11),
('cybersecurity','Cybersecurity Consultation','software-development-group',12),
('graphic-design','Graphic Design','design-multimedia',13),
('logo-branding','Logo & Branding Design','design-multimedia',14),
('video-editing','Video Editing','design-multimedia',15),
('photo-editing','Photo Editing','design-multimedia',16),
('3d-modeling','3D Modeling & Rendering','design-multimedia',17),
('animation','Animation & Motion Graphics','design-multimedia',18),
('audio-editing','Audio Editing & Sound Design','design-multimedia',19),
('presentation-design','Presentation & PowerPoint Design','design-multimedia',20),
('content-writing','Content Writing','writing-language-documents',21),
('copywriting','Copywriting','writing-language-documents',22),
('proofreading','Proofreading & Editing','writing-language-documents',23),
('translation','Translation & Transcription','writing-language-documents',24),
('document-formatting','Document Formatting','writing-language-documents',25),
('research','Research & Information Gathering','writing-language-documents',26),
('data-entry','Data Entry','data-analytics',27),
('data-analysis','Data Analysis','data-analytics',28),
('data-visualization','Data Visualization','data-analytics',29),
('spreadsheet','Excel & Spreadsheet Tasks','data-analytics',30),
('data-cleaning','Data Cleaning','data-analytics',31),
('machine-learning','Machine Learning & AI Tasks','data-analytics',32),
('digital-marketing','Digital Marketing','marketing-online-business',33),
('social-media','Social Media Management','marketing-online-business',34),
('seo','SEO (Search Engine Optimization)','marketing-online-business',35),
('ecommerce','E-commerce Support','marketing-online-business',36),
('wordpress','WordPress & CMS Management','marketing-online-business',37),
('virtual-assistance','Virtual Assistance','administrative-educational',38),
('email-calendar','Email & Calendar Management','administrative-educational',39),
('academic-support','Academic & Educational Support','administrative-educational',40)
) AS v(slug,name,parent_slug,position)
JOIN ref.category p ON p.mode='forge' AND p.slug=v.parent_slug
ON CONFLICT (mode,slug) DO UPDATE SET parent_id=EXCLUDED.parent_id;
